namespace Elvorysa.Mobile.Authentication;

public interface IRefreshCredentialStore
{
    Task<string?> ReadAsync();
    Task WriteAsync(string credential);
    void Remove();
}

// Optional credential migration performed under CustomerSession's transition gate.
public interface IBiometricRefreshCredentialStore : IRefreshCredentialStore
{
    Task<bool> ConfigureBiometricsAsync(bool enabled,string credential,CancellationToken ct);
}
