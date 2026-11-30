using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.ApiClient;
using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;

namespace Elvorysa.Mobile.Services;

public sealed class CheckoutApi(HttpClient http, CustomerSession session, PublicCatalogCache cache)
{
    public Task<CheckoutAvailability> Availability(SessionIdentity owner, CancellationToken ct) =>
        Send<CheckoutAvailability>(owner, HttpMethod.Get, "api/v1/checkout/availability", null, ct);
    public Task<CheckoutQuote> Quote(SessionIdentity owner, CheckoutQuoteRequest input, CancellationToken ct) =>
        Send<CheckoutQuote>(owner, HttpMethod.Post, "api/v1/checkout/quote", input, ct);
    public Task<CheckoutOrderDto> Place(SessionIdentity owner, PlaceCheckoutOrderRequest input, CancellationToken ct) =>
        Send<CheckoutOrderDto>(owner, HttpMethod.Post, "api/v1/checkout/orders", input, ct);
    public Task<CheckoutOrderDto> Order(SessionIdentity owner, Guid id, CancellationToken ct) =>
        Send<CheckoutOrderDto>(owner, HttpMethod.Get, $"api/v1/checkout/orders/{id:D}", null, ct);
    public Task<PageResult<CheckoutOrderDto>> Orders(SessionIdentity owner, int page, CancellationToken ct) =>
        Send<PageResult<CheckoutOrderDto>>(owner, HttpMethod.Get, $"api/v1/checkout/orders?page={page}", null, ct);
    public Task<bool> Cancel(SessionIdentity owner, Guid id, CancellationToken ct) =>
        Send<bool>(owner, HttpMethod.Post, $"api/v1/checkout/orders/{id:D}/cancel", null, ct);
    public Task<bool> Withdraw(SessionIdentity owner, Guid id, CancellationToken ct) =>
        Send<bool>(owner, HttpMethod.Post, $"api/v1/checkout/orders/{id:D}/withdraw-cancellation", null, ct);
    public Task<GuestCartMergeResult> Merge(SessionIdentity owner, CheckoutLine[] items, CancellationToken ct) =>
        Send<GuestCartMergeResult>(owner, HttpMethod.Post, "api/v1/shopping/cart/merge", new MergeGuestCartRequest(items), ct);
    public Task<PublicOffersDto> Offers(CancellationToken ct) => Public<PublicOffersDto>("api/v1/offers", ct);
    private Task<T> Public<T>(string route, CancellationToken ct) where T : class =>
        cache.ReadAsync(route, token => http.GetDataAsync<T>(route, token), ct);

    private async Task<T> Send<T>(SessionIdentity owner, HttpMethod method, string path, object? input, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await session.GetAccessTokenAsync(ct, owner));
        if (input is not null) request.Content = JsonContent.Create(input);
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            await session.RejectAccessTokenAsync(owner, request.Headers.Authorization?.Parameter);
        var data = await response.ReadDataAsync<T>(ct);
        if (!ReferenceEquals(owner, session.Identity)) throw new HttpRequestException("Session changed.", null, HttpStatusCode.Unauthorized);
        return data;
    }
}
