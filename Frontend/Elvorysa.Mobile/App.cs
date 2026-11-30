using Microsoft.AspNetCore.Components.WebView.Maui;
using Elvorysa.Mobile.State;
namespace Elvorysa.Mobile;
public sealed class App : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var view = new BlazorWebView { HostPage = "wwwroot/index.html" };
        view.RootComponents.Add(new RootComponent { Selector = "#app", ComponentType = typeof(Components.MobileHome) });
        var window = new Window(new MobilePage { Content = view });
        window.Resumed += (_, _) => NativeEvents.Resume();
        return window;
    }
    private sealed class MobilePage : ContentPage
    {
        protected override bool OnBackButtonPressed() => NativeEvents.TryBack() || base.OnBackButtonPressed();
    }
}
