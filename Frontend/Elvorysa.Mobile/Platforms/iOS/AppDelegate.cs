#if ELVORYSA_FIREBASE
using Plugin.FirebasePushNotifications;
#endif
using Foundation;
using UIKit;
using Elvorysa.Mobile.State;
namespace Elvorysa.Mobile;
[Register("AppDelegate")]
public sealed class AppDelegate : MauiUIApplicationDelegate
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
#if ELVORYSA_FIREBASE
    [Export("application:didRegisterForRemoteNotificationsWithDeviceToken:")]
    public void RegisteredForRemoteNotifications(UIApplication application, NSData token) =>
        IFirebasePushNotification.Current.RegisteredForRemoteNotifications(token);
    [Export("application:didFailToRegisterForRemoteNotificationsWithError:")]
    public void FailedToRegisterForRemoteNotifications(UIApplication application, NSError error) =>
        IFirebasePushNotification.Current.FailedToRegisterForRemoteNotifications(error);
    [Export("application:didReceiveRemoteNotification:fetchCompletionHandler:")]
    public void DidReceiveRemoteNotification(UIApplication application, NSDictionary userInfo, Action<UIBackgroundFetchResult> completion)
    {
        IFirebasePushNotification.Current.DidReceiveRemoteNotification(userInfo);
        completion(UIBackgroundFetchResult.NoData);
    }
#endif
    public override bool ContinueUserActivity(UIApplication application, NSUserActivity userActivity, UIApplicationRestorationHandler completionHandler) =>
        NativeEvents.Receive(userActivity.WebPageUrl?.AbsoluteString) || base.ContinueUserActivity(application,userActivity,completionHandler);
    public override bool OpenUrl(UIApplication app, NSUrl url, NSDictionary options) =>
        NativeEvents.Receive(url.AbsoluteString) || base.OpenUrl(app, url, options);
}
