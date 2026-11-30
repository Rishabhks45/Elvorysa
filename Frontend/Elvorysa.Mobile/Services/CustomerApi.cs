using System.Net.Http.Headers;
using Elvorysa.ApiClient;
using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;

namespace Elvorysa.Mobile.Services;

public interface ICustomerApi
{
    Task<CmsHomepage> GetHomepageAsync(CancellationToken ct = default);
    Task<PageResult<ProductDto>> GetProductsAsync(string? query, int page, CancellationToken ct = default);
    Task<CustomerCartDto> GetCartAsync(CancellationToken ct = default);
    Task<WishlistItemDto[]> GetWishlistAsync(CancellationToken ct = default);
}

public sealed class CustomerApi(HttpClient http, CustomerSession session) : ICustomerApi
{
    public Task<CmsHomepage> GetHomepageAsync(CancellationToken ct = default) =>
        http.GetDataAsync<CmsHomepage>("api/v1/cms/homepage", ct);
    public Task<PageResult<ProductDto>> GetProductsAsync(string? query, int page, CancellationToken ct = default) =>
        http.GetDataAsync<PageResult<ProductDto>>($"api/v1/products?page={page}&pageSize=20&q={Uri.EscapeDataString(query ?? "")}", ct);
    public Task<CustomerCartDto> GetCartAsync(CancellationToken ct = default) =>
        GetCustomerAsync<CustomerCartDto>("api/v1/shopping/cart", ct);
    public Task<WishlistItemDto[]> GetWishlistAsync(CancellationToken ct = default) =>
        GetCustomerAsync<WishlistItemDto[]>("api/v1/shopping/wishlist", ct);

    private async Task<T> GetCustomerAsync<T>(string path, CancellationToken ct)
    {
        var token = await session.GetAccessTokenAsync(ct);
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request, ct);
        return await response.ReadDataAsync<T>(ct);
    }
}

public static class ApiErrors
{
    public static string Describe(Exception ex) => ex switch
    {
        UnauthorizedAccessException => "Only customer accounts can sign in.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized } => "Your credentials or session are invalid. Please sign in again.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.Forbidden } => "You do not have access to this resource.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.Conflict } => "This request conflicts with an existing record.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.TooManyRequests } => "Too many requests. Please try again later.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.BadRequest } => "Please check the information you entered.",
        OperationCanceledException => "The request timed out or was cancelled. Try again.",
        _ => "Unable to complete the request. Check your connection and try again."
    };
}
