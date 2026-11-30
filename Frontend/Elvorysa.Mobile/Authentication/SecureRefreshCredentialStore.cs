using Microsoft.Maui.Storage;
namespace Elvorysa.Mobile.Authentication;

public sealed class SecureRefreshCredentialStore : IRefreshCredentialStore
{
    private const string StorageKey = "elvorysa.customer.refresh.v1";
    public Task<string?> ReadAsync() => SecureStorage.Default.GetAsync(StorageKey);
    public Task WriteAsync(string credential) => SecureStorage.Default.SetAsync(StorageKey, credential);
    public void Remove() => SecureStorage.Default.Remove(StorageKey);
}
