using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace Elvorysa.IntegrationTests;
public sealed class RazorpayWebhookTests(AuthTestFactory factory) : IClassFixture<AuthTestFactory>
{
    private const string Secret = "test-only-webhook-secret";
    private static string Sign(byte[] bytes) => Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(Secret), bytes));

    [Fact]
    public async Task ReceiveForwardsExactSignedBytesAndReturnsRawReceipt()
    {
        var inbox = new RecordingInbox();
        using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IRazorpayWebhookInbox>();
            services.AddSingleton<IRazorpayWebhookInbox>(inbox);
        }));
        using var client = app.CreateClient();
        var payload = Encoding.UTF8.GetBytes("{ \"entity\" : \"event\" }\n");
        var signature = Sign(payload);
        using var message = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/razorpay/test");
        message.Content = new ByteArrayContent(payload);
        message.Headers.Add("X-Razorpay-Signature", signature);
        message.Headers.Add("x-razorpay-event-id", "evt_test");

        using var response = await client.SendAsync(message);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new WebhookReceipt(true), await response.Content.ReadFromJsonAsync<WebhookReceipt>());
        Assert.Equal(PaymentGatewayMode.Test, inbox.Mode);
        Assert.Equal("evt_test", inbox.EventId);
        Assert.Equal(signature, inbox.Signature);
        Assert.Equal(payload, inbox.Body);
    }

    private sealed class RecordingInbox : IRazorpayWebhookInbox
    {
        public PaymentGatewayMode? Mode { get; private set; }
        public string? EventId { get; private set; }
        public string? Signature { get; private set; }
        public byte[]? Body { get; private set; }

        public Task<WebhookReceipt> ReceiveAsync(PaymentGatewayMode mode, string eventId, string signature, byte[] rawBody, CancellationToken ct)
        {
            (Mode, EventId, Signature, Body) = (mode, eventId, signature, rawBody);
            return Task.FromResult(new WebhookReceipt(true));
        }

        public Task<bool> RetryAsync(Guid eventId,Guid actor,CancellationToken ct)=>throw new NotSupportedException();

        public Task<PageResult<RazorpayWebhookEventDto>> ListAsync(WebhookEventSearch search, CancellationToken ct) =>
            throw new NotSupportedException();
    }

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
    [Fact]
    public async Task ProductionRejectsPlainHttpWebhookWithoutTrustedBffSecret()
    {
        const string secret = "bff-test-secret-0123456789abcdef0123456789abcdef";
        var inbox = new RecordingInbox();
        using var app = factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Production");
            b.UseSetting("TrustedBff:AllowHttp", "true");
            b.UseSetting("TrustedBff:Secret", secret);
            b.ConfigureTestServices(services =>
            {
                services.RemoveAll<IRazorpayWebhookInbox>();
                services.AddSingleton<IRazorpayWebhookInbox>(inbox);
            });
        });
        using var client = app.CreateClient();
        var payload = Encoding.UTF8.GetBytes("""{"entity":"event"}""");
        using var message = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/razorpay/test");
        message.Content = new ByteArrayContent(payload);
        message.Headers.Add("X-Razorpay-Signature", Sign(payload));
        message.Headers.Add("x-razorpay-event-id", "evt_untrusted");
        message.Headers.Add("X-Elvorysa-Forwarded-Proto", "https");

        using var response = await client.SendAsync(message);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
    [Fact]
    public async Task ProductionAcceptsTrustedBffForwardedHttpsWebhook()
    {
        const string secret = "bff-test-secret-0123456789abcdef0123456789abcdef";
        var inbox = new RecordingInbox();
        using var app = factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Production");
            b.UseSetting("TrustedBff:AllowHttp", "true");
            b.UseSetting("TrustedBff:Secret", secret);
            b.ConfigureTestServices(services =>
            {
                services.RemoveAll<IRazorpayWebhookInbox>();
                services.AddSingleton<IRazorpayWebhookInbox>(inbox);
            });
        });
        using var client = app.CreateClient();
        var payload = Encoding.UTF8.GetBytes("""{"entity":"event"}""");
        using var message = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/razorpay/test");
        message.Content = new ByteArrayContent(payload);
        message.Headers.Add("X-Razorpay-Signature", Sign(payload));
        message.Headers.Add("x-razorpay-event-id", "evt_trusted");
        message.Headers.Add("X-Elvorysa-Forwarded-Proto", "https");
        message.Headers.Add("X-Elvorysa-Bff-Secret", secret);

        using var response = await client.SendAsync(message);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("evt_trusted", inbox.EventId);
        Assert.Equal(payload, inbox.Body);
    }
}
