using Elvorysa.Contracts;
namespace Elvorysa.WebServer.Services.Shopping;
public sealed record ShoppingUpdate(long SessionVersion,Guid? Owner,CustomerCartDto? Cart=null,WishlistItemDto[]? Wishlist=null);
public interface IShoppingService
{
    event Action<ShoppingUpdate>? Updated;
    Task<CustomerCartDto> GetCartAsync();
    Task<WishlistItemDto[]> GetWishlistAsync();
    Task<int> GetGuestBagCountAsync();
    Task<CustomerCartDto> SetCartItemAsync(Guid variantId,int quantity);
    Task<CustomerCartDto> AddCartItemAsync(Guid variantId);
    Task<WishlistItemDto[]> SetWishlistAsync(Guid productId,bool saved);
}
