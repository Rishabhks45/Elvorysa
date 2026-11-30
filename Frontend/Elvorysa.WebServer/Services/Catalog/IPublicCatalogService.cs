using Elvorysa.Contracts;
namespace Elvorysa.WebServer.Services.Catalog;

public interface IPublicCatalogService
{
    Task<CmsHomepage> GetHomepageAsync(CancellationToken ct = default);
    Task<CategoryDto[]> GetCategoriesAsync(CancellationToken ct = default);
    Task<BrandDto[]> GetBrandsAsync(CancellationToken ct = default);
    Task<SeoSettingsInput> GetSeoAsync(CancellationToken ct = default);
    Task<PublicProductDetail> GetProductAsync(string slug, CancellationToken ct = default);
    Task<PageResult<ProductDto>> GetProductsAsync(string query = "", CancellationToken ct = default);
    Task<CatalogFilterMetadata> GetFiltersAsync(Guid? categoryId, CancellationToken ct = default);
}

public sealed record HomepageSnapshot(CmsHomepage Cms, CategoryDto[] Categories, BrandDto[] Brands,
    ProductDto[] Products, SeoSettingsInput Seo);
public sealed record ProductPageSnapshot(string Slug, PublicProductDetail Product, SeoSettingsInput? Seo);
public sealed record CatalogPageSnapshot(string Uri, CategoryDto[] Categories, BrandDto[] Brands,
    CatalogFilterMetadata Metadata, PageResult<ProductDto> Products, Guid? CategoryId, Guid? BrandId);
