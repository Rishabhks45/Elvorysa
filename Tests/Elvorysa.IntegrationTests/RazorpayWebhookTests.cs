using System.Net;
using System.Security.Cryptography;
using System.Text;
using Elvorysa.Application.Payments;
using Xunit;

namespace Elvorysa.IntegrationTests;
public sealed class RazorpayWebhookTests(AuthTestFactory factory) : IClassFixture<AuthTestFactory>
{
    private const string Secret = "test-only-webhook-secret";
    private static string Sign(byte[] bytes) => Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Secret), bytes));

    [Fact]
    public void SignatureUsesExactRawBodyAndSecret()
    {
        var body = Encoding.UTF8.GetBytes("""{"event":"payment.captured"}""");
        var signature = Sign(body);
        Assert.True(RazorpayWebhookSignature.Verify(body, signature, Secret));
        Assert.False(RazorpayWebhookSignature.Verify(Encoding.UTF8.GetBytes("""{ "event":"payment.captured"}"""), signature, Secret));
        Assert.False(RazorpayWebhookSignature.Verify(body, signature, "other-secret"));
        Assert.False(RazorpayWebhookSignature.Verify(body, new string('z', 64), Secret));
    }
    [Fact]
    public void ExtractsPaymentMetadataWithoutCustomerData()
    {
        var body = Encoding.UTF8.GetBytes("""
        {"entity":"event","account_id":"acc_example","event":"payment.captured","created_at":1700000000,"payload":{"payment":{"entity":{"id":"pay_example","order_id":"order_example","amount":49900,"currency":"INR","status":"captured","email":"test@example.invalid"}}}}
        """);
        var data = RazorpayEventParser.Parse(body);
        Assert.True(data.IsSupported);
        Assert.Equal("pay_example", data.PaymentId);
        Assert.Equal("order_example", data.OrderId);
        Assert.Equal(49900L, data.AmountMinor);
        Assert.Equal("INR", data.Currency);
    }
    [Fact]
    public void ExtractsRefundMetadataFromRefundEntity()
    {
        var data = RazorpayEventParser.Parse(Encoding.UTF8.GetBytes("""
        {"entity":"event","event":"refund.processed","payload":{"refund":{"entity":{"id":"rfnd_example","payment_id":"pay_example","amount":500,"status":"processed","currency":"INR"}}}}
        """));
        Assert.Equal("rfnd_example", data.RefundId);
        Assert.Equal("pay_example", data.PaymentId);
        Assert.Equal(500L, data.AmountMinor);
    }
    [Fact]
    public void RejectsMalformedSupportedEvent() => Assert.Throws<GatewayConfigurationException>(() =>
        RazorpayEventParser.Parse(Encoding.UTF8.GetBytes("""{"entity":"event","event":"payment.captured","payload":{}}""")));
    [Fact]
    public async Task MissingSignatureRejectedBeforeDatabase()
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsync("/api/v1/webhooks/razorpay/test", new StringContent("{}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    [Fact]
    public async Task UnknownModeRejectedBeforeDatabase()
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsync("/api/v1/webhooks/razorpay/unknown", new StringContent("{}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
    [Fact]
    public async Task EventHistoryRequiresAuthentication()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/v1/admin/payment-gateways/razorpay/webhook-events");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
