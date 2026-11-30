using Foundation;
using UIKit;
using Elvorysa.Mobile.State;
namespace Elvorysa.Mobile;
[Register("AppDelegate")]
public sealed class AppDelegate : MauiUIApplicationDelegate
{
    protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
    public override bool OpenUrl(UIApplication app, NSUrl url, NSDictionary options) =>
        NativeEvents.Receive(url.AbsoluteString) || base.OpenUrl(app, url, options);
}
