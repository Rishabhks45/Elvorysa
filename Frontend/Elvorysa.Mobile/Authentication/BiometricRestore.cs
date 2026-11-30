using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
using Plugin.Maui.Biometric;

namespace Elvorysa.Mobile.Authentication;

// Local user-presence gate for restoring a saved session, not a replacement for
// server authentication or hardware-bound cryptographic credential protection.
public sealed class BiometricRestore
{
    private const string Preference = "elvorysa.biometric.restore.v1";
    public bool Enabled => Preferences.Default.Get(Preference, false);
    public async Task<bool> ConfirmAsync(CancellationToken ct = default)
    {
        return await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            var service = BiometricAuthenticationService.Default;
            if (await service.GetAuthenticationStatusAsync() != BiometricHwStatus.Success) return false;
            var result = await service.AuthenticateAsync(new AuthenticationRequest
            {
                Title = "Unlock ELVORYSA",
                Subtitle = "Confirm your identity",
                Description = "Use your enrolled fingerprint or face to restore your saved session.",
                NegativeText = "Cancel",
                AllowPasswordAuth = false
            }, ct);
            return result.Status == BiometricResponseStatus.Success;
        });
    }

    internal void SetPreference(bool enabled) => Preferences.Default.Set(Preference, enabled);

    public void Clear() => Preferences.Default.Remove(Preference);
}

public sealed class BiometricRestoreRequiredException() : Exception("Biometric unlock was not completed.");
