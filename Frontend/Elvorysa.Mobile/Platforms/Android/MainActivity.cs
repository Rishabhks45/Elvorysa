using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Elvorysa.Mobile.State;
namespace Elvorysa.Mobile;
[Activity(Theme="@style/Maui.SplashTheme", MainLauncher=true, Exported=true, LaunchMode=LaunchMode.SingleTop, ConfigurationChanges=ConfigChanges.ScreenSize|ConfigChanges.Orientation|ConfigChanges.UiMode|ConfigChanges.ScreenLayout|ConfigChanges.SmallestScreenSize|ConfigChanges.Density)]
[IntentFilter(new[] { Android.Content.Intent.ActionView }, Categories=new[] { Android.Content.Intent.CategoryDefault, Android.Content.Intent.CategoryBrowsable }, DataScheme="elvorysa", DataHost="product")]
[IntentFilter(new[] { Android.Content.Intent.ActionView }, Categories=new[] { Android.Content.Intent.CategoryDefault, Android.Content.Intent.CategoryBrowsable }, DataScheme="elvorysa", DataHost="collections")]
public sealed class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        if (Intent?.Action == Android.Content.Intent.ActionView) NativeEvents.Receive(Intent.DataString);
    }
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (intent?.Action == Android.Content.Intent.ActionView) NativeEvents.Receive(intent.DataString);
    }
}
