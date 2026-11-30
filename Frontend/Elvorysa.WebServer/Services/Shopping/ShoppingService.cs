using Elvorysa.Contracts;
using Elvorysa.WebServer.Models;
using Microsoft.JSInterop;
namespace Elvorysa.WebServer.Services.Shopping;

// Circuit-scoped. Successful writes publish the authoritative API response,
// rather than issuing another pair of GET requests just to refresh the header.
public sealed class ShoppingService(UiApi api,IJSRuntime js,UiSession session) : IShoppingService
{
    private Task<CustomerCartDto>? cartRead;
    private Task<WishlistItemDto[]>? wishlistRead;
    private long cartVersion=-1,wishlistVersion=-1;
    private readonly SemaphoreSlim cartWrites=new(1,1);
    public event Action<ShoppingUpdate>? Updated;
    public Task<CustomerCartDto> GetCartAsync()
    {
        if(cartVersion==session.Version&&cartRead is {IsCompleted:false})return cartRead;
        cartVersion=session.Version;
        return cartRead=api.Get<CustomerCartDto>("shopping/cart");
    }
    public Task<WishlistItemDto[]> GetWishlistAsync()
    {
        if(wishlistVersion==session.Version&&wishlistRead is {IsCompleted:false})return wishlistRead;
        wishlistVersion=session.Version;
        return wishlistRead=api.Get<WishlistItemDto[]>("shopping/wishlist");
    }
    public async Task<int> GetGuestBagCountAsync()=>(await GuestBag.Read(js)).Sum(x=>x.Quantity);
    private async Task<CustomerCartDto> SetCore(Guid variantId,int quantity)
    {
        var version=session.Version;var owner=session.User?.Id;
        var result=await api.Send<CustomerCartDto>("PUT","backend/shopping/cart/items/"+variantId,new SetCartItemRequest(quantity),notifyShopping:false);
        cartRead=null;
        Updated?.Invoke(new(version,owner,Cart:result));
        return result;
    }
    public async Task<CustomerCartDto> SetCartItemAsync(Guid variantId,int quantity)
    {
        var version=session.Version;
        await cartWrites.WaitAsync();
        try
        {
            if(version!=session.Version)throw new UiApiException(401,"Session changed. Please try again.");
            return await SetCore(variantId,quantity);
        }
        finally{cartWrites.Release();}
    }
    public async Task<CustomerCartDto> AddCartItemAsync(Guid variantId)
    {
        var version=session.Version;
        await cartWrites.WaitAsync();
        try
        {
            if(version!=session.Version)throw new UiApiException(401,"Session changed. Please try again.");
            var cart=await api.Get<CustomerCartDto>("shopping/cart");
            if(version!=session.Version)throw new UiApiException(401,"Session changed. Please try again.");
            var quantity=(cart.Items.FirstOrDefault(x=>x.VariantId==variantId)?.Quantity??0)+1;
            return await SetCore(variantId,quantity);
        }
        finally{cartWrites.Release();}
    }
    public async Task<WishlistItemDto[]> SetWishlistAsync(Guid productId,bool saved)
    {
        var version=session.Version;var owner=session.User?.Id;
        var result=await api.Send<WishlistItemDto[]>(saved?"PUT":"DELETE","backend/shopping/wishlist/"+productId,saved?new object():null,notifyShopping:false);
        wishlistRead=null;
        Updated?.Invoke(new(version,owner,Wishlist:result));
        return result;
    }
}
