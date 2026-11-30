using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Elvorysa.Contracts;
using MediatR;

namespace Elvorysa.Application.Payments;

public static class RazorpayWebhookSignature
{
    public static bool Verify(ReadOnlySpan<byte> body, string? signature, string secret)
    {
        if (signature is not { Length: 64 } || string.IsNullOrEmpty(secret)) return false;
        byte[] supplied;
        try { supplied = Convert.FromHexString(signature); }
        catch (FormatException) { return false; }
        var key = Encoding.UTF8.GetBytes(secret);
        try { return CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(key, body), supplied); }
        finally { CryptographicOperations.ZeroMemory(key); }
    }
}

public sealed record RazorpayEventMetadata(string EventType, string? AccountId, string? OrderId, string? PaymentId,
    string? RefundId, long? AmountMinor, string? Currency, string? EntityStatus, DateTimeOffset? CreatedAt)
{
    public bool IsSupported => RazorpayWebhookEvents.Recommended.Contains(EventType, StringComparer.Ordinal);
}
public static class RazorpayEventParser
{
    private static JsonElement Get(JsonElement value, string key) =>
        value.ValueKind == JsonValueKind.Object && value.TryGetProperty(key, out var found) ? found : default;
    private static string? Str(JsonElement value, string key, int max)
    {
        var element = Get(value, key);
        if (element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;
        if (element.ValueKind != JsonValueKind.String) throw new GatewayConfigurationException("Invalid webhook field.");
        var result = element.GetString();
        if (result?.Length > max) throw new GatewayConfigurationException("Invalid webhook field length.");
        return string.IsNullOrWhiteSpace(result) ? null : result;
    }
    private static long? Number(JsonElement value, string key)
    {
        var element = Get(value, key);
        if (element.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;
        if (element.ValueKind != JsonValueKind.Number || !element.TryGetInt64(out var n) || n < 0)
            throw new GatewayConfigurationException("Invalid webhook number.");
        return n;
    }
    public static RazorpayEventMetadata Parse(byte[] body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body, new JsonDocumentOptions { MaxDepth = 32 });
            var root = doc.RootElement;
            if (Str(root, "entity", 20) != "event") throw new GatewayConfigurationException("Invalid webhook envelope.");
            var type = Str(root, "event", 100) ?? throw new GatewayConfigurationException("Missing event type.");
            var account = Str(root, "account_id", 100);
            var payload = Get(root, "payload");
            var payment = Get(Get(payload, "payment"), "entity");
            var order = Get(Get(payload, "order"), "entity");
            var refund = Get(Get(payload, "refund"), "entity");
            var isRefund = type.StartsWith("refund.", StringComparison.Ordinal);
            var isOrder = type == "order.paid";
            var entity = isRefund ? refund : isOrder ? order : payment;
            var paymentId = Str(payment, "id", 200) ?? Str(refund, "payment_id", 200);
            var orderId = Str(order, "id", 200) ?? Str(payment, "order_id", 200);
            var refundId = Str(refund, "id", 200);
            var created = Number(root, "created_at");
            var result = new RazorpayEventMetadata(type, account, orderId, paymentId, refundId, Number(entity, "amount"), Str(entity, "currency", 3), Str(entity, "status", 50), created.HasValue ? DateTimeOffset.FromUnixTimeSeconds(created.Value) : null);
            if (result.IsSupported && (isRefund ? refundId is null || paymentId is null : isOrder ? orderId is null : paymentId is null))
                throw new GatewayConfigurationException("Webhook is missing a required gateway reference.");
            return result;
        }
        catch (JsonException) { throw new GatewayConfigurationException("Invalid webhook JSON."); }
        catch (ArgumentOutOfRangeException) { throw new GatewayConfigurationException("Invalid webhook timestamp."); }
    }
}
public interface IRazorpayWebhookInbox
{
    Task<WebhookReceipt> ReceiveAsync(PaymentGatewayMode mode, string eventId, string signature, byte[] rawBody, CancellationToken ct);
    Task<PageResult<RazorpayWebhookEventDto>> ListAsync(WebhookEventSearch search, CancellationToken ct);
    Task<bool> RetryAsync(Guid eventId,Guid actor,CancellationToken ct);
}
public sealed record RazorpayWebhookEventsQuery(WebhookEventSearch Search) : IRequest<PageResult<RazorpayWebhookEventDto>>;
public sealed record ReceiveRazorpayWebhookCommand(PaymentGatewayMode Mode, string EventId, string Signature, byte[] RawBody)
    : IRequest<WebhookReceipt>;

public sealed class ReceiveRazorpayWebhookHandler(IRazorpayWebhookInbox inbox) : IRequestHandler<ReceiveRazorpayWebhookCommand, WebhookReceipt>
{
    public Task<WebhookReceipt> Handle(ReceiveRazorpayWebhookCommand request, CancellationToken ct) =>
        inbox.ReceiveAsync(request.Mode, request.EventId, request.Signature, request.RawBody, ct);
}

public sealed class RazorpayWebhookEventsHandler(IRazorpayWebhookInbox inbox) : IRequestHandler<RazorpayWebhookEventsQuery, PageResult<RazorpayWebhookEventDto>>
{
    public Task<PageResult<RazorpayWebhookEventDto>> Handle(RazorpayWebhookEventsQuery request, CancellationToken ct) => inbox.ListAsync(request.Search, ct);
}

public sealed record RetryRazorpayWebhookCommand(Guid EventId,Guid Actor):IRequest<bool>;
public sealed class RetryRazorpayWebhookHandler(IRazorpayWebhookInbox inbox):IRequestHandler<RetryRazorpayWebhookCommand,bool>
{
    public Task<bool> Handle(RetryRazorpayWebhookCommand x,CancellationToken ct)=>inbox.RetryAsync(x.EventId,x.Actor,ct);
}
