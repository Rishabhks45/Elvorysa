using Elvorysa.Contracts;
using Elvorysa.WebServer.Models;
namespace Elvorysa.WebServer.Services.Catalog;

// Public data only: keep authenticated operations on the existing secured BFF.
public sealed class PublicCatalogService(IPublicStoreReader reader) : IPublicCatalogService
{
    public Task<CmsHomepage> GetHomepageAsync(CancellationToken ct = default) =>
        reader.Get<CmsHomepage>("cms/homepage", ct);
    public Task<CategoryDto[]> GetCategoriesAsync(CancellationToken ct = default) =>
        reader.Get<CategoryDto[]>("categories", ct);
    public Task<BrandDto[]> GetBrandsAsync(CancellationToken ct = default) =>
        reader.Get<BrandDto[]>("brands", ct);
    public async Task<SeoSettingsInput> GetSeoAsync(CancellationToken ct = default) =>
        (await reader.Get<PublicStoreSettings>("store-settings", ct)).Seo;
    public Task<PublicProductDetail> GetProductAsync(string slug, CancellationToken ct = default) =>
        reader.Get<PublicProductDetail>("products/" + Uri.EscapeDataString(slug), ct);
    public Task<PageResult<ProductDto>> GetProductsAsync(string query = "", CancellationToken ct = default) =>
        reader.Get<PageResult<ProductDto>>("products" + query, ct);
    public Task<CatalogFilterMetadata> GetFiltersAsync(Guid? categoryId, CancellationToken ct = default) =>
        reader.Get<CatalogFilterMetadata>("catalog-filters" + UiApi.Query(("categoryId", categoryId?.ToString())), ct);
}
