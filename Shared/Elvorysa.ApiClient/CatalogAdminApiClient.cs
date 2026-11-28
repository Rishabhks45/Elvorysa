using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.Contracts;

namespace Elvorysa.ApiClient;

public sealed class CatalogAdminApiClient(HttpClient http)
{
    private const string Base = "api/v1/admin/catalog/";
    public Task<CategoryAdminDto[]> GetCategoriesAsync(string token, CancellationToken ct = default) => Send<CategoryAdminDto[]>(HttpMethod.Get, "categories", token, null, ct);
    public Task<CatalogSaved> SaveCategoryAsync(Guid? id, CategoryInput input, string token, CancellationToken ct = default) => Save("categories", id, input, token, ct);
    public Task ArchiveCategoryAsync(Guid id, string token, CancellationToken ct = default) => Delete($"categories/{id:D}", token, ct);
    public Task<BrandAdminDto[]> GetBrandsAsync(string token, CancellationToken ct = default) => Send<BrandAdminDto[]>(HttpMethod.Get, "brands", token, null, ct);
    public Task<CatalogSaved> SaveBrandAsync(Guid? id, BrandInput input, string token, CancellationToken ct = default) => Save("brands", id, input, token, ct);
    public Task ArchiveBrandAsync(Guid id, string token, CancellationToken ct = default) => Delete($"brands/{id:D}", token, ct);
    public Task<AttributeAdminDto[]> GetAttributesAsync(string token, CancellationToken ct = default) => Send<AttributeAdminDto[]>(HttpMethod.Get, "attributes", token, null, ct);
    public Task<CatalogSaved> SaveAttributeAsync(Guid? id, AttributeInput input, string token, CancellationToken ct = default) => Save("attributes", id, input, token, ct);
    public Task ArchiveAttributeAsync(Guid id, string token, CancellationToken ct = default) => Delete($"attributes/{id:D}", token, ct);
    public Task<AttributeValueAdminDto[]> GetAttributeValuesAsync(string token, CancellationToken ct = default) => Send<AttributeValueAdminDto[]>(HttpMethod.Get, "attribute-values", token, null, ct);
    public Task<CatalogSaved> SaveAttributeValueAsync(Guid? id, AttributeValueInput input, string token, CancellationToken ct = default) => Save("attribute-values", id, input, token, ct);
    public Task ArchiveAttributeValueAsync(Guid id, string token, CancellationToken ct = default) => Delete($"attribute-values/{id:D}", token, ct);
    public Task<CategoryAttributeAdminDto[]> GetCategoryAttributesAsync(string token, CancellationToken ct = default) => Send<CategoryAttributeAdminDto[]>(HttpMethod.Get, "category-attributes", token, null, ct);
    public Task<CatalogSaved> SaveCategoryAttributeAsync(Guid? id, CategoryAttributeInput input, string token, CancellationToken ct = default) => Save("category-attributes", id, input, token, ct);
    public Task ArchiveCategoryAttributeAsync(Guid id, string token, CancellationToken ct = default) => Delete($"category-attributes/{id:D}", token, ct);
    public Task<EffectiveAttributeDto[]> GetEffectiveAttributesAsync(Guid category, string token, CancellationToken ct = default) => Send<EffectiveAttributeDto[]>(HttpMethod.Get, $"categories/{category:D}/effective-attributes", token, null, ct);
    public Task<VariantCombinationDto[]> GenerateVariantsAsync(Guid category, GenerateVariantsRequest input, string token, CancellationToken ct = default) => Send<VariantCombinationDto[]>(HttpMethod.Post, $"categories/{category:D}/generate-variants", token, input, ct);
    public Task<PageResult<ProductAdminSummary>> GetProductsAsync(CatalogAdminSearch search, string token, CancellationToken ct = default) =>
        Send<PageResult<ProductAdminSummary>>(HttpMethod.Get, "products" + CatalogQueryString.Build(("q", search.Query), ("brandId", search.BrandId?.ToString("D")), ("categoryId", search.CategoryId?.ToString("D")), ("status", search.Status?.ToString()), ("page", search.Page.ToString(System.Globalization.CultureInfo.InvariantCulture)), ("pageSize", search.PageSize.ToString(System.Globalization.CultureInfo.InvariantCulture))), token, null, ct);
    public Task<ProductAdminDto> GetProductAsync(Guid id, string token, CancellationToken ct = default) => Send<ProductAdminDto>(HttpMethod.Get, $"products/{id:D}", token, null, ct);
    public Task<CatalogSaved> SaveProductAsync(Guid? id, ProductInput input, string token, CancellationToken ct = default) => Save("products", id, input, token, ct);
    public Task ArchiveProductAsync(Guid id, string token, CancellationToken ct = default) => Delete($"products/{id:D}", token, ct);
    public Task<ProductImportResult> ImportAsync(ProductImportRequest input, string token, CancellationToken ct = default) => Send<ProductImportResult>(HttpMethod.Post, "products/import", token, input, ct);
    public Task<BulkPriceResult> UpdatePricesAsync(BulkPriceRequest input, string token, CancellationToken ct = default) => Send<BulkPriceResult>(HttpMethod.Post, "products/bulk-prices", token, input, ct);

    private Task<CatalogSaved> Save(string path, Guid? id, object input, string token, CancellationToken ct) =>
        Send<CatalogSaved>(id.HasValue ? HttpMethod.Put : HttpMethod.Post, id.HasValue ? $"{path}/{id.Value:D}" : path, token, input, ct);
    private static HttpRequestMessage Request(HttpMethod method, string path, string token, object? input)
    {
        var request = new HttpRequestMessage(method, Base + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (input is not null) request.Content = JsonContent.Create(input, input.GetType());
        return request;
    }
    private async Task<T> Send<T>(HttpMethod method, string path, string token, object? input, CancellationToken ct)
    {
        using var request = Request(method, path, token, input);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct) ?? throw new InvalidOperationException("Empty API response.");
    }
    private async Task Delete(string path, string token, CancellationToken ct)
    {
        using var request = Request(HttpMethod.Delete, path, token, null);
        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
    }
}
