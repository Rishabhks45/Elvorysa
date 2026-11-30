using Elvorysa.Contracts;
using Elvorysa.WebServer.Models;
using Microsoft.JSInterop;
namespace Elvorysa.WebServer.Services.Shopping;
public sealed class ShoppingService(UiApi api, IJSRuntime js) : IShoppingService
{
    public Task<CustomerCartDto> GetCartAsync() => api.Get<CustomerCartDto>("shopping/cart");
    public Task<WishlistItemDto[]> GetWishlistAsync() => api.Get<WishlistItemDto[]>("shopping/wishlist");
    public async Task<int> GetGuestBagCountAsync() => (await GuestBag.Read(js)).Sum(x=>x.Quantity);
}
