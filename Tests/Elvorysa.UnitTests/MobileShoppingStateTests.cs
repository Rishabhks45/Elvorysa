using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;
using Elvorysa.Mobile.Services;
using Elvorysa.Mobile.State;
using Xunit;

namespace Elvorysa.UnitTests;

public sealed class MobileShoppingStateTests
{
    [Fact]
    public async Task ConcurrentAddsAreSerializedAndPublishServerCount()
    {
        var session = new FakeSession();
        session.SignIn(Guid.NewGuid());
        var api = new FakeApi();
        using var state = new ShoppingState(session, api);
        var variant = Guid.NewGuid();
        await Task.WhenAll(state.AddAsync(variant), state.AddAsync(variant));
        Assert.Equal(2, state.Current.BagCount);
        Assert.Equal(2, api.CartReads);
    }

    [Fact]
    public async Task ConcurrentInitialLoadsAreCoalesced()
    {
        var session = new FakeSession();
        session.SignIn(Guid.NewGuid());
        var api = new FakeApi();
        using var state = new ShoppingState(session, api);
        await Task.WhenAll(state.EnsureAsync(), state.EnsureAsync());
        Assert.Equal(1, api.CartReads);
        Assert.Equal(1, api.WishlistReads);
    }

    [Fact]
    public async Task SignOutClearsBothBadgesEvenWhenSameCustomerSignsInAgain()
    {
        var session = new FakeSession();
        var user = Guid.NewGuid();
        session.SignIn(user);
        var api = new FakeApi();
        using var state = new ShoppingState(session, api);
        await state.AddAsync(Guid.NewGuid());
        await state.ToggleWishlistAsync(Guid.NewGuid());
        Assert.Equal(1, state.Current.BagCount);
        Assert.Equal(1, state.Current.WishlistCount);
        session.SignOut();
        Assert.Null(state.Current.Cart);
        Assert.Null(state.Current.Wishlist);
        session.SignIn(user);
        Assert.Equal(0, state.Current.BagCount);
        Assert.Equal(0, state.Current.WishlistCount);
    }

    [Fact]
    public async Task OldResponseCannotPublishAfterAccountChange()
    {
        var session = new FakeSession();
        session.SignIn(Guid.NewGuid());
        var api = new FakeApi();
        using var state = new ShoppingState(session, api);
        var delayed = new TaskCompletionSource<CustomerCartDto>(TaskCreationOptions.RunContinuationsAsynchronously);
        api.DelayedCart = delayed;
        var read = state.EnsureAsync();
        session.SignOut();
        session.SignIn(Guid.NewGuid());
        delayed.SetResult(new(null, [new(Guid.NewGuid(), Guid.NewGuid(), "Previous item", "old", "old", 10, 1, 1, true)], 10));
        await Assert.ThrowsAsync<HttpRequestException>(() => read);
        Assert.Null(state.Current.Cart);
        Assert.Null(state.Current.Wishlist);
    }

    [Fact]
    public async Task MergePublishesServerCartAndDoesNotInventQuantity()
    {
        var session = new FakeSession();
        session.SignIn(Guid.NewGuid());
        var api = new FakeApi();
        using var state = new ShoppingState(session, api);
        var variant = Guid.NewGuid();
        CustomerCartDto server = new(null, [new(variant, Guid.NewGuid(), "Product", "product", "sku", 10, 3, 20, true)], 30);
        await state.MergeAsync(session.Identity!, () => Task.FromResult(new GuestCartMergeResult(server, [])));
        Assert.Equal(3, state.Current.BagCount);
        Assert.Same(server, state.Current.Cart);
    }

    [Fact]
    public async Task WishlistToggleUsesServerResponse()
    {
        var session = new FakeSession();
        session.SignIn(Guid.NewGuid());
        var api = new FakeApi();
        using var state = new ShoppingState(session, api);
        var product = Guid.NewGuid();
        await state.ToggleWishlistAsync(product);
        Assert.Equal(1, state.Current.WishlistCount);
        await state.ToggleWishlistAsync(product);
        Assert.Equal(0, state.Current.WishlistCount);
    }

    private sealed class FakeSession : ISessionIdentitySource
    {
        public SessionIdentity? Identity { get; private set; }
        public event Action? Changed;
        public void SignIn(Guid id) { Identity = new(id); Changed?.Invoke(); }
        public void SignOut() { Identity = null; Changed?.Invoke(); }
    }

    private sealed class FakeApi : ICustomerApi
    {
        private CustomerCartDto cart = new(null, [], 0);
        private WishlistItemDto[] wishlist = [];
        public int CartReads, WishlistReads;
        public TaskCompletionSource<CustomerCartDto>? DelayedCart;
        public Task<CmsHomepage> GetHomepageAsync(CancellationToken ct = default) => throw new NotSupportedException();
        public Task<PageResult<ProductDto>> GetProductsAsync(string? query, int page, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<PublicProductDetail> GetProductAsync(string slug, CancellationToken ct = default) => throw new NotSupportedException();
        public async Task<CustomerCartDto> GetCartAsync(SessionIdentity owner, CancellationToken ct = default)
        {
            CartReads++;
            if (DelayedCart is { } delayed) return await delayed.Task.WaitAsync(ct);
            await Task.Yield();
            return cart;
        }
        public Task<WishlistItemDto[]> GetWishlistAsync(SessionIdentity owner, CancellationToken ct = default)
        { WishlistReads++; return Task.FromResult(wishlist); }
        public Task<CustomerCartDto> SetCartAsync(SessionIdentity owner, Guid variantId, int quantity, CancellationToken ct = default)
        {
            cart = new(null, quantity == 0 ? [] : [new(variantId, Guid.NewGuid(), "Product", "product", "sku", 10, quantity, 20, true)], quantity * 10);
            return Task.FromResult(cart);
        }
        public Task<WishlistItemDto[]> SetWishlistAsync(SessionIdentity owner, Guid productId, bool saved, CancellationToken ct = default)
        {
            wishlist = saved ? [new(productId, "Product", "product", "brand", true)] : [];
            return Task.FromResult(wishlist);
        }
    }
}
