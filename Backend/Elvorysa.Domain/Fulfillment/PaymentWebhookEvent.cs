namespace Elvorysa.Domain.Fulfillment;

// Durable inbox: store only reconciliation metadata, not raw customer/payment PII.
public sealed class PaymentWebhookEvent
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Provider { get; set; } = "Razorpay";
    public string Mode { get; set; } = "";
    public string EventId { get; set; } = "";
    public string EventType { get; set; } = "";
    public string PayloadHash { get; set; } = "";
    public string? AccountId { get; set; }
    public string? GatewayOrderId { get; set; }
    public string? GatewayPaymentId { get; set; }
    public string? GatewayRefundId { get; set; }
    public long? AmountMinor { get; set; }
    public string? Currency { get; set; }
    public string? EntityStatus { get; set; }
    public DateTimeOffset? ProviderCreatedAt { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTimeOffset? ProcessedAt { get; set; }
    public int AttemptCount { get; set; }
    public DateTimeOffset? NextAttemptAt { get; set; }
    public string? LastError { get; set; }
}
