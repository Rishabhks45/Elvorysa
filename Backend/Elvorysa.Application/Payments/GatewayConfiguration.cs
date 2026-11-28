using Elvorysa.Contracts;
using MediatR;

namespace Elvorysa.Application.Payments;

public sealed class GatewayConfigurationException(string message, int status = 400) : Exception(message)
{
    public int Status { get; } = status;
}
public interface IGatewaySecretProtector
{
    string Protect(string plaintext, string context);
    string Unprotect(string ciphertext, string context);
}
public interface IRazorpayConfigurationStore
{
    Task<IReadOnlyList<RazorpayConfigurationDto>> ListAsync(CancellationToken ct);
    Task<RazorpayConfigurationDto> SaveAsync(PaymentGatewayMode mode, SaveRazorpayConfigurationRequest input, Guid actor, CancellationToken ct);
}
// Server-only credentials; never return this type from an HTTP endpoint.
public sealed class RazorpayCredentials(string keyId, string keySecret, string? webhookSecret)
{
    public string KeyId { get; } = keyId;
    public string KeySecret { get; } = keySecret;
    public string? WebhookSecret { get; } = webhookSecret;
    public override string ToString() => "Razorpay credentials [redacted]";
}
public interface IRazorpayCredentialReader
{
    Task<RazorpayCredentials> ReadAsync(PaymentGatewayMode mode, CancellationToken ct);
}
public sealed record ListRazorpayConfigurationsQuery() : IRequest<IReadOnlyList<RazorpayConfigurationDto>>;
public sealed record SaveRazorpayConfigurationCommand(PaymentGatewayMode Mode, SaveRazorpayConfigurationRequest Input, Guid Actor) : IRequest<RazorpayConfigurationDto>;
public sealed class GatewayConfigurationHandlers(IRazorpayConfigurationStore store) :
    IRequestHandler<ListRazorpayConfigurationsQuery, IReadOnlyList<RazorpayConfigurationDto>>,
    IRequestHandler<SaveRazorpayConfigurationCommand, RazorpayConfigurationDto>
{
    public Task<IReadOnlyList<RazorpayConfigurationDto>> Handle(ListRazorpayConfigurationsQuery request, CancellationToken ct) => store.ListAsync(ct);
    public Task<RazorpayConfigurationDto> Handle(SaveRazorpayConfigurationCommand request, CancellationToken ct) => store.SaveAsync(request.Mode, request.Input, request.Actor, ct);
}
