using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;
using Elvorysa.Mobile.Services;

namespace Elvorysa.Mobile.State;

// Guest estimates are never submitted as prices. Merge uses the existing idempotent
// max(existing,guest) endpoint. Skipped lines stay visible for explicit removal/retry.
public sealed class GuestBag : IDisposable
{
    private readonly ISessionIdentitySource session;
    private readonly CheckoutApi api;
    private readonly ShoppingState shopping;
    private readonly object sync = new();
    private readonly SemaphoreSlim gate = new(1, 1);
    private const string LegacyKey = "elvorysa.guest.bag.v1";
    private const string CacheKey = "elvorysa.guest.journal.v2";
    private GuestBagJournal journal;
    private readonly List<GuestLine> items = [];
    private SessionIdentity? owner;
    public event Action? Changed;
    public GuestBag(ISessionIdentitySource session, CheckoutApi api, ShoppingState shopping)
    {
        this.session = session; this.api = api; this.shopping = shopping; owner = session.Identity;
        journal = LocalCatalogCache.Read<GuestBagJournal>(CacheKey, 1).FirstOrDefault()
            ?? new(GuestBagJournal.Normalize(LocalCatalogCache.Read<GuestLine>(LegacyKey, 50)), null, []);
        journal = new(GuestBagJournal.Normalize(journal.Guest ?? []), journal.PendingOwner,
            GuestBagJournal.Normalize(journal.Pending ?? []));
        if (owner is not null) journal = journal.Bind(owner.UserId);
        items.AddRange(owner is null ? journal.Guest : journal.Pending);
        Persist();
        session.Changed += SessionChanged;
    }
    private void SessionChanged()
    {
        lock (sync)
        {
            var next = session.Identity;
            if (ReferenceEquals(owner, next)) return;
            // Explicit logout/account switch discards the previous customer's retry.
            // On cold startup, the hidden persisted pending bag is recovered only for
            // its original customer, never silently transferred to another account.
            if (owner is not null) journal = journal.ClearBound();
            if (next is not null) journal = journal.Bind(next.UserId);
            owner = next;
            items.Clear();
            items.AddRange(owner is null ? journal.Guest : journal.Pending);
            Persist();
        }
        Changed?.Invoke();
    }
    public GuestLine[] Items { get { lock (sync) return ReferenceEquals(owner, session.Identity) ? items.ToArray() : []; } }
    public void Add(PublicProductDetail product, PublicVariantDetail variant)
    {
        lock (sync)
        {
            if (session.Identity is not null || owner is not null) throw new InvalidOperationException("Account changed.");
            var existing = items.FindIndex(x => x.VariantId == variant.Id);
            var quantity = (existing < 0 ? 0 : items[existing].Quantity) + 1;
            if (quantity > Math.Min(20, variant.AvailableQuantity)) throw new InvalidOperationException("Requested stock unavailable.");
            if (existing < 0 && items.Count >= 50) throw new InvalidOperationException("Maximum 50 products in your bag.");
            var line = new GuestLine(variant.Id, product.Slug, product.Name, variant.Sku,
                product.Images.FirstOrDefault(x => x.VariantSku == variant.Sku)?.ImageUrl ?? product.Images.FirstOrDefault(x => x.IsPrimary)?.ImageUrl ?? product.Images.FirstOrDefault()?.ImageUrl,
                variant.SellingPrice, quantity, variant.AvailableQuantity);
            if (existing < 0) items.Add(line); else items[existing] = line;
            Persist();
        }
        Changed?.Invoke();
    }
    public void Set(Guid variant, int quantity)
    {
        lock (sync)
        {
            if (!ReferenceEquals(owner, session.Identity)) return;
            var index = items.FindIndex(x => x.VariantId == variant);
            if (index < 0) return;
            if (quantity == 0) items.RemoveAt(index);
            else
            {
                if (owner is not null || quantity < 1 || quantity > Math.Min(20, items[index].Available)) return;
                items[index] = items[index] with { Quantity = quantity };
            }
            Persist();
        }
        Changed?.Invoke();
    }
    public async Task MergeAsync(CancellationToken ct = default)
    {
        var current = session.Identity;
        if (current is null) return;
        await gate.WaitAsync(ct);
        try
        {
            GuestLine[] lines;
            lock (sync)
            {
                if (!ReferenceEquals(owner, current) || !ReferenceEquals(session.Identity, current)) return;
                lines = items.ToArray();
            }
            if (lines.Length == 0) return;
            var result = await shopping.MergeAsync(current, () => api.Merge(current, lines.Select(x => new CheckoutLine(x.VariantId, x.Quantity)).ToArray(), ct), ct);
            lock (sync)
            {
                if (!ReferenceEquals(owner, current) || !ReferenceEquals(session.Identity, current)) return;
                var skipped = result.SkippedVariants.ToHashSet();
                items.RemoveAll(x => lines.Any(y => y.VariantId == x.VariantId) && !skipped.Contains(x.VariantId));
                Persist();
            }
            Changed?.Invoke();
            await shopping.EnsureAsync(ct: ct);
        }
        finally { gate.Release(); }
    }
    private void Persist()
    {
        journal = owner is null ? journal with { Guest = items.ToArray() }
            : journal with { PendingOwner = owner.UserId, Pending = items.ToArray() };
        if (LocalCatalogCache.TryWrite(CacheKey, new[] { journal })) LocalCatalogCache.Remove(LegacyKey);
    }
    public void Dispose() => session.Changed -= SessionChanged;
}
