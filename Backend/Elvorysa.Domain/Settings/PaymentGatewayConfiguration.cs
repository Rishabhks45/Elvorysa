namespace Elvorysa.Domain.Settings;

public sealed class PaymentGatewayConfiguration
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Provider { get; set; } = "Razorpay";
    public string Mode { get; set; } = "";
    public string KeyId { get; set; } = "";
    public string KeySecretEncrypted { get; set; } = "";
    public string? WebhookSecretEncrypted { get; set; }
    public string? PreviousWebhookSecretEncrypted { get; set; }
    public DateTimeOffset? PreviousWebhookSecretExpiresAt { get; set; }
    public string? WebhookAccountId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}
