using Microsoft.Maui.Storage;
using Microsoft.Maui.ApplicationModel;
namespace Elvorysa.Mobile.Authentication;

public sealed class SecureRefreshCredentialStore(BiometricRestore biometrics) : IBiometricRefreshCredentialStore
{
    private const string StorageKey="elvorysa.customer.refresh.v1";
#if IOS
    private const string ProtectedKey="elvorysa.biometric.keychain.v2";
#else
    private const string ProtectedKey="elvorysa.biometric.keystore.v2";
#endif
    private bool Protected=>Preferences.Default.Get(ProtectedKey,false);
    public async Task<string?> ReadAsync()
    {
#if IOS
        if(Protected)return await MainThread.InvokeOnMainThreadAsync(BiometricCredentialVault.Read);
#elif ANDROID
        if(Protected)
        {
            if(!OperatingSystem.IsAndroidVersionAtLeast(30))throw new BiometricRestoreRequiredException();
            return await AndroidBiometricCredentialVault.ReadAsync();
        }
#endif
        if(biometrics.Enabled&&!await biometrics.ConfirmAsync())throw new BiometricRestoreRequiredException();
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
#elif ANDROID
        if(Protected)
        {
            if(!OperatingSystem.IsAndroidVersionAtLeast(30))throw new BiometricRestoreRequiredException();
            AndroidBiometricCredentialVault.Write(credential,false);
            SecureStorage.Default.Remove(StorageKey);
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
#elif ANDROID
        if(OperatingSystem.IsAndroidVersionAtLeast(30))
        {
            if(enabled)
            {
                AndroidBiometricCredentialVault.Remove();
                try
                {
                    AndroidBiometricCredentialVault.Write(credential,true);
                    // Prove the device can actually decrypt using a strong biometric
                    // before discarding the existing encrypted credential.
                    var verified=await AndroidBiometricCredentialVault.ReadAsync();
                    if(!string.Equals(verified,credential,StringComparison.Ordinal))throw new BiometricRestoreRequiredException();
                    ct.ThrowIfCancellationRequested();
                }
                catch
                {
                    AndroidBiometricCredentialVault.Remove();
                    throw;
                }
                SecureStorage.Default.Remove(StorageKey);
                Preferences.Default.Set(ProtectedKey,true);
            }
            else
            {
                await SecureStorage.Default.SetAsync(StorageKey,credential);
                try{AndroidBiometricCredentialVault.Remove();}
                catch{SecureStorage.Default.Remove(StorageKey);throw;}
                Preferences.Default.Remove(ProtectedKey);
            }
        }
        else if(Protected)throw new BiometricRestoreRequiredException();
#endif
        biometrics.SetPreference(enabled);
        return true;
    }
    public void Remove()
    {
        SecureStorage.Default.Remove(StorageKey);
#if IOS
        BiometricCredentialVault.Remove();
#elif ANDROID
        if(OperatingSystem.IsAndroidVersionAtLeast(30))AndroidBiometricCredentialVault.Remove();
#endif
        Preferences.Default.Remove(ProtectedKey);
        biometrics.Clear();
    }
}
