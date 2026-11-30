using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
#if ELVORYSA_FIREBASE
using Plugin.FirebasePushNotifications;
#endif

namespace Elvorysa.Mobile.Services;

// Device-level public notification registration only. Do not use these tokens
// for private order/account notifications until authenticated server registration,
// rotation, sign-out revocation and sender authorization have been implemented.
public sealed class DevicePushNotifications
{
    private const string ConsentKey = "elvorysa.push.public-consent.v1";
#if ELVORYSA_FIREBASE
    public bool Configured => true;
#else
    public bool Configured => false;
#endif
    public bool Consented => Configured && Preferences.Default.Get(ConsentKey, false);
    public async Task<bool> EnableAsync()
    {
#if ELVORYSA_FIREBASE
        return await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            await INotificationPermissions.Current.RequestPermissionAsync();
            await IFirebasePushNotification.Current.RegisterForPushNotificationsAsync();
            if (string.IsNullOrWhiteSpace(IFirebasePushNotification.Current.Token)) return false;
            Preferences.Default.Set(ConsentKey, true);
            return true;
        });
#else
        await Task.CompletedTask;
        return false;
#endif
    }
    public async Task DisableAsync()
    {
#if ELVORYSA_FIREBASE
        await MainThread.InvokeOnMainThreadAsync(async () =>
            await IFirebasePushNotification.Current.UnregisterForPushNotificationsAsync());
#else
        await Task.CompletedTask;
#endif
        Preferences.Default.Remove(ConsentKey);
    }
}
