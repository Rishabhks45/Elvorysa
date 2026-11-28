using System.Globalization;
using System.Net.Http.Json;
using Elvorysa.Contracts;
namespace Elvorysa.ApiClient;
public sealed class ElvorysaClient(HttpClient http)
{
    public Task<ApiHealth?> GetHealthAsync(CancellationToken ct=default)=>http.GetFromJsonAsync<ApiHealth>("api/v1/health",ct);
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct=default)=>await http.GetFromJsonAsync<CategoryDto[]>("api/v1/categories",ct)??[];
    public async Task<IReadOnlyList<BrandDto>> GetBrandsAsync(CancellationToken ct=default)=>await http.GetFromJsonAsync<BrandDto[]>("api/v1/brands",ct)??[];
    public Task<PageResult<ProductDto>?> GetProductsAsync(ProductSearch search,CancellationToken ct=default)
    {
        var query = CatalogQueryString.Build(("q", search.Query), ("page", search.Page.ToString(CultureInfo.InvariantCulture)), ("pageSize", search.PageSize.ToString(CultureInfo.InvariantCulture)), ("brandId", search.BrandId?.ToString("D")), ("categoryId", search.CategoryId?.ToString("D")), ("minPrice", search.MinPrice?.ToString(CultureInfo.InvariantCulture)), ("maxPrice", search.MaxPrice?.ToString(CultureInfo.InvariantCulture)));
        return http.GetFromJsonAsync<PageResult<ProductDto>>("api/v1/products" + query,ct);
    }
    public Task<PublicProductDetail?> GetProductAsync(string slug,CancellationToken ct=default)=>http.GetFromJsonAsync<PublicProductDetail>("api/v1/products/"+Uri.EscapeDataString(slug),ct);
}
internal static class CatalogQueryString
{
    public static string Build(params (string Key, string? Value)[] fields)
    {
        var values = fields.Where(x => !string.IsNullOrWhiteSpace(x.Value)).Select(x => Uri.EscapeDataString(x.Key) + "=" + Uri.EscapeDataString(x.Value!));
        return "?" + string.Join("&", values);
    }
}
