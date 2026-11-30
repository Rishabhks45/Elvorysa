using System.Net;
using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;
using Elvorysa.Mobile.Services;

namespace Elvorysa.Mobile.State;

// One process-wide shopping snapshot, scoped to a specific login instance.
// A single operation gate prevents old reads overwriting successful writes.
// The API response, not optimistic prices/counts, is authoritative.
public sealed record ShoppingSnapshot(SessionIdentity? Owner, CustomerCartDto? Cart, WishlistItemDto[]? Wishlist)
{
    public int BagCount => Cart?.Items.Sum(x => x.Quantity) ?? 0;
    public int WishlistCount => Wishlist?.Length ?? 0;
}

public sealed class ShoppingState : IDisposable
{
    private readonly ISessionIdentitySource session;
    private readonly ICustomerApi api;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly object sync = new();
    private ShoppingSnapshot snapshot = new(null, null, null);
    public event Action? Changed;

    public ShoppingState(ISessionIdentitySource session, ICustomerApi api)
    {
        this.session = session;
        this.api = api;
        session.Changed += Reset;
    }

    public ShoppingSnapshot Current
    {
        get
        {
            lock (sync)
            {
                var owner = session.Identity;
                return ReferenceEquals(snapshot.Owner, owner) ? snapshot : new(owner, null, null);
            }
        }
    }

    private void Reset()
    {
        lock (sync) snapshot = new(session.Identity, null, null);
        Changed?.Invoke();
    }

    private void Check(SessionIdentity owner)
    {
        if (!ReferenceEquals(owner, session.Identity))
            throw new HttpRequestException("Session changed.", null, HttpStatusCode.Unauthorized);
    }

    private void Publish(SessionIdentity owner, CustomerCartDto? cart = null, WishlistItemDto[]? wishlist = null)
    {
        lock (sync)
        {
            Check(owner);
            var previous = ReferenceEquals(snapshot.Owner, owner) ? snapshot : new(owner, null, null);
            snapshot = new(owner, cart ?? previous.Cart, wishlist ?? previous.Wishlist);
        }
        Changed?.Invoke();
    }

    public async Task EnsureAsync(bool force = false, CancellationToken ct = default)
    {
        var owner = session.Identity;
        if (owner is null) return;
        await gate.WaitAsync(ct);
        try
        {
            Check(owner);
            var previous = Current;
            if (!force && previous.Cart is not null && previous.Wishlist is not null) return;
            var cart = api.GetCartAsync(owner, ct);
            var wishlist = api.GetWishlistAsync(owner, ct);
            await Task.WhenAll(cart, wishlist);
            ct.ThrowIfCancellationRequested();
            Publish(owner, await cart, await wishlist);
        }
        finally { gate.Release(); }
    }

    public Task AddAsync(Guid variantId, CancellationToken ct = default) =>
        Mutate(async owner =>
        {
            // Read server quantity inside the write gate so consecutive adds do not lose increments.
            var cart = await api.GetCartAsync(owner, ct);
            var quantity = (cart.Items.FirstOrDefault(x => x.VariantId == variantId)?.Quantity ?? 0) + 1;
            Publish(owner, cart: await api.SetCartAsync(owner, variantId, quantity, ct));
        }, ct);

    // Serialize guest recovery and reorder with ordinary cart mutations and reads.
    public async Task<GuestCartMergeResult> MergeAsync(SessionIdentity owner, Func<Task<GuestCartMergeResult>> merge, CancellationToken ct = default)
    {
        await gate.WaitAsync(ct);
        try
        {
            Check(owner);
            var result = await merge();
            Publish(owner, cart: result.Cart);
            return result;
        }
        finally { gate.Release(); }
    }

    public Task SetQuantityAsync(Guid variantId, int quantity, CancellationToken ct = default) =>
        Mutate(async owner => Publish(owner, cart: await api.SetCartAsync(owner, variantId, quantity, ct)), ct);

    public Task SetWishlistAsync(Guid productId, bool saved, CancellationToken ct = default) =>
        Mutate(async owner => Publish(owner, wishlist: await api.SetWishlistAsync(owner, productId, saved, ct)), ct);

    public Task ToggleWishlistAsync(Guid productId, CancellationToken ct = default) =>
        Mutate(async owner =>
        {
            var wishlist = Current.Wishlist ?? await api.GetWishlistAsync(owner, ct);
            Check(owner);
            var saved = wishlist.Any(x => x.ProductId == productId);
            Publish(owner, wishlist: await api.SetWishlistAsync(owner, productId, !saved, ct));
        }, ct);

    private async Task Mutate(Func<SessionIdentity, Task> action, CancellationToken ct)
    {
        var owner = session.Identity ?? throw new HttpRequestException("Sign in required.", null, HttpStatusCode.Unauthorized);
        await gate.WaitAsync(ct);
        try { Check(owner); await action(owner); }
        finally { gate.Release(); }
    }

    public void Dispose()
    {
        session.Changed -= Reset;
    }
}
