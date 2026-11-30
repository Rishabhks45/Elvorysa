using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Storage;
using Elvorysa.Mobile.Authentication;
using Elvorysa.Contracts;
#if ELVORYSA_FIREBASE
using Plugin.FirebasePushNotifications;
#endif
namespace Elvorysa.Mobile.Services;

public sealed class DevicePushNotifications(PushRegistrationApi api,CustomerSession session)
{
    private const string ConsentKey="elvorysa.push.customer-consent.v2";
    private const string InstallationKey="elvorysa.push.installation.v1";
    private readonly SemaphoreSlim gate=new(1,1);
    private static Guid Installation
    {
        get
        {
            if(Guid.TryParse(Preferences.Default.Get(InstallationKey,""),out var id)&&id!=Guid.Empty)return id;
            id=Guid.NewGuid();Preferences.Default.Set(InstallationKey,id.ToString("D"));return id;
        }
    }
#if ELVORYSA_FIREBASE
    public bool Configured=>true;
#else
    public bool Configured=>false;
#endif
    public bool Consented=>Configured&&session.Identity is { } owner&&Preferences.Default.Get(ConsentKey,"")==owner.UserId.ToString("D");
    public async Task<bool> EnableAsync(CancellationToken ct=default)
    {
#if ELVORYSA_FIREBASE
        var owner=session.Identity??throw new UnauthorizedAccessException();
        await gate.WaitAsync(ct);
        try
        {
            var token=await MainThread.InvokeOnMainThreadAsync(async ()=>
            {
                await INotificationPermissions.Current.RequestPermissionAsync();
                await IFirebasePushNotification.Current.RegisterForPushNotificationsAsync();
                return IFirebasePushNotification.Current.Token;
            });
            if(string.IsNullOrWhiteSpace(token)||!ReferenceEquals(owner,session.Identity))return false;
            var result=await api.Register(owner,new(Installation,token,DevicePlatformName),ct);
            if(result.Registered&&ReferenceEquals(owner,session.Identity))
            {Preferences.Default.Set(ConsentKey,owner.UserId.ToString("D"));return true;}
            return false;
        }
        finally{gate.Release();}
#else
        await Task.CompletedTask;return false;
#endif
    }
    public async Task SyncAsync(CancellationToken ct=default)
    {
#if ELVORYSA_FIREBASE
        if(!Consented||session.Identity is not { } owner)return;
        await gate.WaitAsync(ct);
        try
        {
            if(!Consented||!ReferenceEquals(owner,session.Identity))return;
            var token=IFirebasePushNotification.Current.Token;
            if(!string.IsNullOrWhiteSpace(token))await api.Register(owner,new(Installation,token,DevicePlatformName),ct);
        }
        finally{gate.Release();}
#else
        await Task.CompletedTask;
#endif
    }
    public async Task DisableAsync(CancellationToken ct=default,bool localOnly=false)
    {
        await gate.WaitAsync(ct);
        try
        {
#if ELVORYSA_FIREBASE
            if(!localOnly&&Consented&&session.Identity is { } owner)await api.Remove(owner,Installation,ct);
            if(Configured)await MainThread.InvokeOnMainThreadAsync(async ()=>await IFirebasePushNotification.Current.UnregisterForPushNotificationsAsync());
#endif
            Preferences.Default.Remove(ConsentKey);
        }
        finally{gate.Release();}
    }
    private static string DevicePlatformName=>OperatingSystem.IsAndroid()?"Android":"iOS";
}
