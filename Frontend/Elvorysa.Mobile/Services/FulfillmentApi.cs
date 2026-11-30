using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.ApiClient;
using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;

namespace Elvorysa.Mobile.Services;

public sealed class FulfillmentApi(HttpClient http, CustomerSession session)
{
    public Task<PageResult<ReturnRecordDto>> Returns(SessionIdentity owner, int page, CancellationToken ct) =>
        Send<PageResult<ReturnRecordDto>>(owner, HttpMethod.Get, $"api/v1/customer/returns?page={page}", null, ct);
    public Task<ReturnableItemDto[]> Returnable(SessionIdentity owner, Guid order, CancellationToken ct) =>
        Send<ReturnableItemDto[]>(owner, HttpMethod.Get, $"api/v1/customer/returns/orders/{order:D}", null, ct);
    public Task<ReturnRecordDto> RequestReturn(SessionIdentity owner, RequestReturnInput input, CancellationToken ct) =>
        Send<ReturnRecordDto>(owner, HttpMethod.Post, "api/v1/customer/returns", input, ct);
    public Task<GstInvoiceDocument> Invoice(SessionIdentity owner, Guid order, CancellationToken ct) =>
        Send<GstInvoiceDocument>(owner, HttpMethod.Get, $"api/v1/customer/gst-invoices/{order:D}", null, ct);
    public Task<GstInvoiceDocument[]> Credits(SessionIdentity owner, Guid order, CancellationToken ct) =>
        Send<GstInvoiceDocument[]>(owner, HttpMethod.Get, $"api/v1/customer/gst-invoices/{order:D}/credits", null, ct);
    public Task<GstInvoicePdf> Pdf(SessionIdentity owner, Guid order, Guid? refund, CancellationToken ct) =>
        Send<GstInvoicePdf>(owner, HttpMethod.Get, $"api/v1/customer/gst-invoices/{order:D}" + (refund is Guid id ? $"/credits/{id:D}/pdf" : "/pdf"), null, ct);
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
