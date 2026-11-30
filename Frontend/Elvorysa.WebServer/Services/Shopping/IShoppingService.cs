using Elvorysa.Contracts;
namespace Elvorysa.WebServer.Services.Shopping;
public interface IShoppingService
{
    Task<CustomerCartDto> GetCartAsync();
    Task<WishlistItemDto[]> GetWishlistAsync();
    Task<int> GetGuestBagCountAsync();
}
