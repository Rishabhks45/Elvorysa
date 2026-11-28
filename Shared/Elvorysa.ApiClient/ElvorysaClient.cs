using System.Net.Http.Json;
using Elvorysa.Contracts;
namespace Elvorysa.ApiClient;
public sealed class ElvorysaClient(HttpClient http)
{
    public Task<ApiHealth?> GetHealthAsync(CancellationToken ct=default)=>http.GetFromJsonAsync<ApiHealth>("api/v1/health",ct);
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct=default)=>await http.GetFromJsonAsync<CategoryDto[]>("api/v1/categories",ct)??[];
    public async Task<IReadOnlyList<BrandDto>> GetBrandsAsync(CancellationToken ct=default)=>await http.GetFromJsonAsync<BrandDto[]>("api/v1/brands",ct)??[];
    public Task<PageResult<ProductDto>?> GetProductsAsync(ProductSearch search,CancellationToken ct=default)=>http.GetFromJsonAsync<PageResult<ProductDto>>($"api/v1/products?q={Uri.EscapeDataString(search.Query??"")}&page={search.Page}&pageSize={search.PageSize}&brandId={search.BrandId}&categoryId={search.CategoryId}&minPrice={search.MinPrice?.ToString(System.Globalization.CultureInfo.InvariantCulture)}&maxPrice={search.MaxPrice?.ToString(System.Globalization.CultureInfo.InvariantCulture)}",ct);
    public Task<PublicProductDetail?> GetProductAsync(string slug,CancellationToken ct=default)=>http.GetFromJsonAsync<PublicProductDetail>("api/v1/products/"+Uri.EscapeDataString(slug),ct);
}
