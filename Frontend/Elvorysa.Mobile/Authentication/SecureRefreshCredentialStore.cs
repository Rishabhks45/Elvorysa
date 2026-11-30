using Microsoft.Maui.Storage;
#if IOS
using Microsoft.Maui.ApplicationModel;
#endif
namespace Elvorysa.Mobile.Authentication;

public sealed class SecureRefreshCredentialStore(BiometricRestore biometrics) : IBiometricRefreshCredentialStore
{
    private const string StorageKey = "elvorysa.customer.refresh.v1";
#if IOS
    private const string ProtectedKey = "elvorysa.biometric.keychain.v2";
    private bool Protected => Preferences.Default.Get(ProtectedKey,false);
#endif

    public async Task<string?> ReadAsync()
    {
#if IOS
        // The marker is routing metadata only. A protected token is never
        // read through the ordinary SecureStorage fallback, even on failure.
        if(Protected)
            return await MainThread.InvokeOnMainThreadAsync(BiometricCredentialVault.Read);
#endif
        // Legacy installations and Android use the application-level prompt.
        if (biometrics.Enabled && !await biometrics.ConfirmAsync())
            throw new BiometricRestoreRequiredException();
        return await SecureStorage.Default.GetAsync(StorageKey);
    }

    public async Task WriteAsync(string credential)
    {
#if IOS
        if(Protected||biometrics.Enabled)
        {
            await MainThread.InvokeOnMainThreadAsync(()=>BiometricCredentialVault.Write(credential));
            SecureStorage.Default.Remove(StorageKey);
            Preferences.Default.Set(ProtectedKey,true);
            return;
        }
#endif
        await SecureStorage.Default.SetAsync(StorageKey,credential);
    }

    public async Task<bool> ConfigureBiometricsAsync(bool enabled,string credential,CancellationToken ct)
    {
        if(!await biometrics.ConfirmAsync(ct))return false;
        ct.ThrowIfCancellationRequested();
#if IOS
        if(enabled)
        {
            await MainThread.InvokeOnMainThreadAsync(()=>BiometricCredentialVault.Write(credential));
            SecureStorage.Default.Remove(StorageKey);
            Preferences.Default.Set(ProtectedKey,true);
        }
        else
        {
            await SecureStorage.Default.SetAsync(StorageKey,credential);
            try{await MainThread.InvokeOnMainThreadAsync(BiometricCredentialVault.Remove);}
            catch{SecureStorage.Default.Remove(StorageKey);throw;}
            Preferences.Default.Remove(ProtectedKey);
        }
#endif
        biometrics.SetPreference(enabled);
        return true;
    }

    public void Remove()
    {
        SecureStorage.Default.Remove(StorageKey);
#if IOS
        BiometricCredentialVault.Remove();
        Preferences.Default.Remove(ProtectedKey);
#endif
        biometrics.Clear();
    }
}
