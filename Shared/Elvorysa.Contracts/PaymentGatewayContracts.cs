namespace Elvorysa.Contracts;

public enum PaymentGatewayMode { Test = 1, Live = 2 }

// Write-only secret fields. Use a new secret when replacing a key ID.
public sealed class SaveRazorpayConfigurationRequest
{
    public string KeyId { get; init; } = "";
    public string? KeySecret { get; init; }
    public string? WebhookSecret { get; init; }
}
public sealed record RazorpayConfigurationDto(PaymentGatewayMode Mode, string KeyId, bool HasKeySecret, bool HasWebhookSecret, DateTimeOffset? UpdatedAt);
