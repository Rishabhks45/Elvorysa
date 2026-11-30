namespace Elvorysa.Contracts;

public enum PaymentGatewayMode { Test = 1, Live = 2 }

// Write-only secret fields. Use a new secret when replacing a key ID.
public sealed class SaveRazorpayConfigurationRequest
{
    public string KeyId { get; init; } = "";
    public string? KeySecret { get; init; }
    public string? WebhookSecret { get; init; }
    public string? WebhookAccountId { get; init; }
}
public sealed record RazorpayConfigurationDto(PaymentGatewayMode Mode, string KeyId, bool HasKeySecret, bool HasWebhookSecret, DateTimeOffset? UpdatedAt, string? WebhookAccountId = null, DateTimeOffset? PreviousWebhookSecretExpiresAt = null)
{
    public string WebhookPath => "/api/v1/webhooks/razorpay/" + Mode.ToString().ToLowerInvariant();
    public IReadOnlyList<string> RecommendedEvents => RazorpayWebhookEvents.Recommended;
}
public static class RazorpayWebhookEvents
{
    public static IReadOnlyList<string> Recommended { get; } = Array.AsReadOnly(new[]
    {
        "payment.authorized", "payment.captured", "payment.failed", "order.paid",
        "refund.created", "refund.processed", "refund.failed"
    });
}
public sealed record RazorpayWebhookEventDto(Guid Id, string Mode, string EventId, string EventType, string? AccountId,
    string? GatewayOrderId, string? GatewayPaymentId, string? GatewayRefundId, long? AmountMinor, string? Currency,
    string? EntityStatus, DateTimeOffset? ProviderCreatedAt, DateTimeOffset ReceivedAt, string Status, DateTimeOffset? ProcessedAt, int AttemptCount=0, DateTimeOffset? NextAttemptAt=null, string? LastError=null);
public sealed record WebhookEventSearch(PaymentGatewayMode? Mode = null, string? Status = null, int Page = 1, int PageSize = 50);
public sealed record WebhookReceipt(bool Duplicate);
