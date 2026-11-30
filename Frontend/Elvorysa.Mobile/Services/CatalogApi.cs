using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.ApiClient;
using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;

namespace Elvorysa.Mobile.Services;

public interface ICatalogApi
{
    Task<CategoryDto[]> CategoriesAsync(CancellationToken ct = default);
    Task<BrandDto[]> BrandsAsync(CancellationToken ct = default);
    Task<CatalogFilterMetadata> FiltersAsync(Guid? category, CancellationToken ct = default);
    Task<PageResult<ProductDto>> ProductsAsync(ProductSearch search, CancellationToken ct = default);
    Task<PageResult<CmsOption>> CollectionsAsync(int page, CancellationToken ct = default);
    Task<CmsPublicCollection> CollectionAsync(string slug, CancellationToken ct = default);
    Task<PageResult<ReviewDto>> ReviewsAsync(Guid product, int page, CancellationToken ct = default);
    Task<ReviewDto> SubmitReviewAsync(SessionIdentity owner, Guid product, ReviewInput input, CancellationToken ct = default);
}

public sealed class CatalogApi(HttpClient http, CustomerSession session, PublicCatalogCache cache) : ICatalogApi
{
    public Task<CategoryDto[]> CategoriesAsync(CancellationToken ct = default) => Public<CategoryDto[]>("api/v1/categories", ct);
    public Task<BrandDto[]> BrandsAsync(CancellationToken ct = default) => Public<BrandDto[]>("api/v1/brands", ct);
    public Task<CatalogFilterMetadata> FiltersAsync(Guid? category, CancellationToken ct = default) =>
        Public<CatalogFilterMetadata>("api/v1/catalog-filters" + (category is Guid id ? $"?categoryId={id:D}" : ""), ct);
    public Task<PageResult<ProductDto>> ProductsAsync(ProductSearch search, CancellationToken ct = default) =>
        Public<PageResult<ProductDto>>(CatalogRequests.Products(search), ct);
    public Task<PageResult<CmsOption>> CollectionsAsync(int page, CancellationToken ct = default) =>
        Public<PageResult<CmsOption>>($"api/v1/cms/collections?page={page}&pageSize=24", ct);
    public Task<CmsPublicCollection> CollectionAsync(string slug, CancellationToken ct = default) =>
        Public<CmsPublicCollection>("api/v1/cms/collections/" + Uri.EscapeDataString(slug), ct);
    public Task<PageResult<ReviewDto>> ReviewsAsync(Guid product, int page, CancellationToken ct = default) =>
        http.GetDataAsync<PageResult<ReviewDto>>($"api/v1/reviews/{product:D}?page={page}&pageSize=12", ct);
    private Task<T> Public<T>(string route, CancellationToken ct) where T : class =>
        cache.ReadAsync(route, token => http.GetDataAsync<T>(route, token), ct);

    public async Task<ReviewDto> SubmitReviewAsync(SessionIdentity owner, Guid product, ReviewInput input, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"api/v1/reviews/{product:D}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await session.GetAccessTokenAsync(ct, owner));
        request.Content = JsonContent.Create(input);
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            await session.RejectAccessTokenAsync(owner, request.Headers.Authorization?.Parameter);
        var review = await response.ReadDataAsync<ReviewDto>(ct);
        if (!ReferenceEquals(owner, session.Identity)) throw new HttpRequestException("Session changed.", null, System.Net.HttpStatusCode.Unauthorized);
        return review;
    }
}
