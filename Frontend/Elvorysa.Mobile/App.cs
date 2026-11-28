using Microsoft.AspNetCore.Components.WebView.Maui;
namespace Elvorysa.Mobile;
public sealed class App:Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var view=new BlazorWebView{HostPage="wwwroot/index.html"};
        view.RootComponents.Add(new RootComponent{Selector="#app",ComponentType=typeof(Components.MobileHome)});
        return new Window(new ContentPage{Content=view});
    }
}
