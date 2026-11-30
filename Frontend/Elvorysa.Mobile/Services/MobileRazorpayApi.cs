using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.ApiClient;
using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;

namespace Elvorysa.Mobile.Services;

public sealed class MobileRazorpayApi(HttpClient http, CustomerSession session)
{
    public Task<RazorpayCheckoutSession> CreateAsync(SessionIdentity owner, Guid order, CancellationToken ct) =>
        Send<RazorpayCheckoutSession>(owner, order, HttpMethod.Post, "/create-order", null, ct);
    public Task<RazorpayPaymentStatus> VerifyAsync(SessionIdentity owner, Guid order, VerifyRazorpayPaymentRequest input, CancellationToken ct) =>
        Send<RazorpayPaymentStatus>(owner, order, HttpMethod.Post, "/verify", input, ct);
    public Task<RazorpayPaymentStatus> StatusAsync(SessionIdentity owner, Guid order, CancellationToken ct) =>
        Send<RazorpayPaymentStatus>(owner, order, HttpMethod.Get, "", null, ct);

    private async Task<T> Send<T>(SessionIdentity owner, Guid order, HttpMethod method, string suffix, object? input, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, $"api/v1/orders/{order:D}/payments/razorpay" + suffix);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await session.GetAccessTokenAsync(ct, owner));
        if (input is not null) request.Content = JsonContent.Create(input);
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            await session.RejectAccessTokenAsync(owner, request.Headers.Authorization?.Parameter);
        var result = await response.ReadDataAsync<T>(ct);
        if (!ReferenceEquals(owner, session.Identity)) throw new HttpRequestException("Session changed.", null, HttpStatusCode.Unauthorized);
        return result;
    }
}
