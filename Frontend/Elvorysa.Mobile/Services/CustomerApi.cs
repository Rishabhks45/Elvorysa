using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.ApiClient;
using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;

namespace Elvorysa.Mobile.Services;

public sealed class CustomerApi(HttpClient http, CustomerSession session, PublicCatalogCache cache) : ICustomerApi
{
    public Task<CmsHomepage> GetHomepageAsync(CancellationToken ct = default) =>
        Public<CmsHomepage>("api/v1/cms/homepage", ct);
    public Task<PageResult<ProductDto>> GetProductsAsync(string? query, int page, CancellationToken ct = default) =>
        Public<PageResult<ProductDto>>($"api/v1/products?page={page}&pageSize=20&q={Uri.EscapeDataString(query ?? "")}", ct);
    public Task<PublicProductDetail> GetProductAsync(string slug, CancellationToken ct = default) =>
        Public<PublicProductDetail>("api/v1/products/" + Uri.EscapeDataString(slug), ct);
    public Task<CustomerCartDto> GetCartAsync(SessionIdentity owner, CancellationToken ct = default) =>
        SendCustomerAsync<CustomerCartDto>(HttpMethod.Get, "api/v1/shopping/cart", owner, null, ct);
    public Task<WishlistItemDto[]> GetWishlistAsync(SessionIdentity owner, CancellationToken ct = default) =>
        SendCustomerAsync<WishlistItemDto[]>(HttpMethod.Get, "api/v1/shopping/wishlist", owner, null, ct);
    public Task<CustomerCartDto> SetCartAsync(SessionIdentity owner, Guid variantId, int quantity, CancellationToken ct = default) =>
        SendCustomerAsync<CustomerCartDto>(HttpMethod.Put, $"api/v1/shopping/cart/items/{variantId:D}", owner, new SetCartItemRequest(quantity), ct);
    public Task<WishlistItemDto[]> SetWishlistAsync(SessionIdentity owner, Guid productId, bool saved, CancellationToken ct = default) =>
        SendCustomerAsync<WishlistItemDto[]>(saved ? HttpMethod.Put : HttpMethod.Delete, $"api/v1/shopping/wishlist/{productId:D}", owner, null, ct);

    private Task<T> Public<T>(string route, CancellationToken ct) where T : class =>
        cache.ReadAsync(route, token => http.GetDataAsync<T>(route, token), ct);

    private async Task<T> SendCustomerAsync<T>(HttpMethod method, string path, SessionIdentity owner, object? body, CancellationToken ct)
    {
        var token = await session.GetAccessTokenAsync(ct, owner);
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            await session.RejectAccessTokenAsync(owner, request.Headers.Authorization?.Parameter);
        var result = await response.ReadDataAsync<T>(ct);
        if (!ReferenceEquals(owner, session.Identity)) throw new HttpRequestException("Session changed.", null, System.Net.HttpStatusCode.Unauthorized);
        return result;
    }
}

public static class ApiErrors
{
    public static string Describe(Exception ex) => ex switch
    {
        UnauthorizedAccessException => "Only customer accounts can sign in.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized } => "Your credentials or session are invalid. Please sign in again.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.Forbidden } => "You do not have access to this resource.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.Conflict } => "Price, stock, or record status may have changed. Refresh before retrying.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.NotFound } => "This item or document is not available.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.ServiceUnavailable } => "The store is temporarily unavailable. Try again later.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.TooManyRequests } => "Too many requests. Please try again later.",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.BadRequest } => "Please check the information you entered.",
        HttpRequestException { StatusCode: null } => "Cannot reach the store API. Check your connection and whether the backend is running.",
        HttpRequestException => "The store API returned an unexpected response. Please try again later.",
        System.Text.Json.JsonException => "The store API returned invalid data. Check the configured API endpoint.",
        InvalidOperationException { Message: "Invalid API response." } => "The store API returned an invalid response. Please try again later.",
        OperationCanceledException => "The request timed out or was cancelled. Try again.",
        _ => "Unable to complete the request. Check your connection and try again."
    };
}
