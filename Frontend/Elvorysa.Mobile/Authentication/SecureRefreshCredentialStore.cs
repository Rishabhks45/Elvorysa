using Microsoft.Maui.Storage;
namespace Elvorysa.Mobile.Authentication;

public sealed class SecureRefreshCredentialStore(BiometricRestore biometrics) : IRefreshCredentialStore
{
    private const string StorageKey = "elvorysa.customer.refresh.v1";
    public async Task<string?> ReadAsync()
    {
        if (biometrics.Enabled && !await biometrics.ConfirmAsync())
            throw new BiometricRestoreRequiredException();
        return await SecureStorage.Default.GetAsync(StorageKey);
    }
    public Task WriteAsync(string credential) => SecureStorage.Default.SetAsync(StorageKey, credential);
    public void Remove() { SecureStorage.Default.Remove(StorageKey); biometrics.Clear(); }
}
