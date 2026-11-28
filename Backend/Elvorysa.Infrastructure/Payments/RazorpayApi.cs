using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Elvorysa.Application.Payments;

namespace Elvorysa.Infrastructure.Payments;

public sealed class RazorpayApi(HttpClient http) : IRazorpayApi
{
    private async Task<JsonDocument> Send(HttpMethod method, string path, RazorpayCredentials credentials, object? data, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, new Uri("https://api.razorpay.com/v1/" + path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials.KeyId + ":" + credentials.KeySecret)));
        if (data is not null) request.Content = JsonContent.Create(data);
        try
        {
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode)
                throw new GatewayConfigurationException("Razorpay rejected the request. Check gateway configuration and provider dashboard.", 502);
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var buffer = new MemoryStream();
            var chunk = new byte[8192]; int n;
            while ((n = await stream.ReadAsync(chunk.AsMemory(), ct)) != 0)
            {
                if (buffer.Length + n > 262144) throw new GatewayConfigurationException("Unexpected gateway response size.", 502);
                await buffer.WriteAsync(chunk.AsMemory(0,n),ct);
            }
            return JsonDocument.Parse(buffer.ToArray());
        }
        catch (HttpRequestException) { throw new GatewayConfigurationException("Razorpay request outcome unknown. Check provider dashboard before retrying.", 502); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new GatewayConfigurationException("Razorpay request timed out. Check provider dashboard before retrying.", 502); }
        catch (JsonException) { throw new GatewayConfigurationException("Invalid gateway response.", 502); }
    }
    private static string String(JsonElement x, string key) => x.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : throw new GatewayConfigurationException("Missing gateway response field.", 502);
    private static long Number(JsonElement x, string key) => x.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n) ? n : throw new GatewayConfigurationException("Invalid gateway amount.", 502);
    private static GatewayOrder Order(JsonElement x) => new(String(x,"id"),Number(x,"amount"),String(x,"currency"),String(x,"receipt"),String(x,"status"));
    public async Task<GatewayOrder> CreateOrderAsync(RazorpayCredentials credentials, long amount, string receipt, CancellationToken ct)
    {
        using var doc = await Send(HttpMethod.Post,"orders",credentials,new { amount, currency="INR",receipt,partial_payment=false },ct);
        return Order(doc.RootElement);
    }
    public async Task<GatewayOrder> GetOrderAsync(RazorpayCredentials credentials, string id, CancellationToken ct)
    {
        if (!RazorpayPaymentRules.ValidId(id,"order_")) throw new GatewayConfigurationException("Invalid gateway order ID.");
        using var doc = await Send(HttpMethod.Get,"orders/"+id,credentials,null,ct);
        return Order(doc.RootElement);
    }
    public async Task<GatewayPayment> GetPaymentAsync(RazorpayCredentials credentials, string id, CancellationToken ct)
    {
        if (!RazorpayPaymentRules.ValidId(id,"pay_")) throw new GatewayConfigurationException("Invalid gateway payment ID.");
        using var doc = await Send(HttpMethod.Get,"payments/"+id,credentials,null,ct);
        var x = doc.RootElement;
        return new(String(x,"id"),String(x,"order_id"),Number(x,"amount"),String(x,"currency"),String(x,"status"),
            x.TryGetProperty("captured",out var cap) && cap.ValueKind == JsonValueKind.True,Number(x,"amount_refunded"));
    }
}
