using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.Contracts;

namespace Elvorysa.ApiClient;

public sealed class RazorpayPaymentApiClient(HttpClient http)
{
    private static string Path(Guid orderId)=>$"api/v1/orders/{orderId:D}/payments/razorpay";
    public Task<RazorpayCheckoutSession> CreateAsync(Guid orderId,string token,CancellationToken ct=default)=>Send<RazorpayCheckoutSession>(HttpMethod.Post,Path(orderId)+"/create-order",token,null,ct);
    public Task<RazorpayPaymentStatus> VerifyAsync(Guid orderId,VerifyRazorpayPaymentRequest value,string token,CancellationToken ct=default)=>Send<RazorpayPaymentStatus>(HttpMethod.Post,Path(orderId)+"/verify",token,value,ct);
    public Task<RazorpayPaymentStatus> StatusAsync(Guid orderId,string token,CancellationToken ct=default)=>Send<RazorpayPaymentStatus>(HttpMethod.Get,Path(orderId),token,null,ct);
    private async Task<T> Send<T>(HttpMethod method,string path,string token,object? value,CancellationToken ct)
    {
        using var request=new HttpRequestMessage(method,path);
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
        if(value is not null)request.Content=JsonContent.Create(value,value.GetType());
        using var response=await http.SendAsync(request,ct);
        return await response.ReadDataAsync<T>(ct);
    }
}
