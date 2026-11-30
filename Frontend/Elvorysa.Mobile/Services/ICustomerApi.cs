using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;

namespace Elvorysa.Mobile.Services;

public interface ICustomerApi
{
    Task<CmsHomepage> GetHomepageAsync(CancellationToken ct = default);
    Task<PageResult<ProductDto>> GetProductsAsync(string? query, int page, CancellationToken ct = default);
    Task<PublicProductDetail> GetProductAsync(string slug, CancellationToken ct = default);
    Task<CustomerCartDto> GetCartAsync(SessionIdentity owner, CancellationToken ct = default);
    Task<WishlistItemDto[]> GetWishlistAsync(SessionIdentity owner, CancellationToken ct = default);
    Task<CustomerCartDto> SetCartAsync(SessionIdentity owner, Guid variantId, int quantity, CancellationToken ct = default);
    Task<WishlistItemDto[]> SetWishlistAsync(SessionIdentity owner, Guid productId, bool saved, CancellationToken ct = default);
}

