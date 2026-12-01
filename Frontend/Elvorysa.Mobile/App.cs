using Microsoft.AspNetCore.Components.WebView.Maui;
using Elvorysa.Mobile.State;
namespace Elvorysa.Mobile;
public sealed class App : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        var view = new BlazorWebView { HostPage = "wwwroot/index.html" };
#if DEBUG && ANDROID
        var api = Configuration.ApiConfiguration.Load();
        if (Configuration.ApiConfiguration.IsEmulatorApi(api.BaseAddress))
        {
            view.WebResourceRequested += (_, args) =>
            {
                if (!string.Equals(args.Method, "GET", StringComparison.OrdinalIgnoreCase) ||
                    args.Uri is not { Scheme: "https", Host: "0.0.0.1" } uri ||
                    !uri.AbsolutePath.StartsWith("/__elvorysa-media/", StringComparison.Ordinal))
                    return;

                var target = api.ImageUrl("/" + uri.AbsolutePath["/__elvorysa-media/".Length..]);
                if (Services.PublicImageCache.TryGetAllowedMediaType(target, api.BaseAddress) is not { } mime)
                    return;

                args.Handled = true;
                args.SetResponse(200, "OK", mime, FetchEmulatorMediaAsync(new Uri(target!), mime));
            };
        }
#endif
        view.RootComponents.Add(new RootComponent { Selector = "#app", ComponentType = typeof(Components.MobileHome) });
        var window = new Window(new MobilePage { Content = view });
        window.Resumed += (_, _) => NativeEvents.Resume();
        return window;
    }
#if DEBUG && ANDROID
    private static readonly HttpClient EmulatorMediaHttp = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    private static Task<Stream> FetchEmulatorMediaAsync(Uri uri, string mime) => Task.Run<Stream>(async () =>
    {
        const int MaxDevMediaBytes = 8 * 1024 * 1024;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            using var response = await EmulatorMediaHttp.SendAsync(request, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode ||
                response.Content.Headers.ContentLength > MaxDevMediaBytes ||
                response.Content.Headers.ContentType?.MediaType != mime)
                return Stream.Null;

            await using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
            using var memory = new MemoryStream();
            var buffer = new byte[16384];
            int read;
            while ((read = await stream.ReadAsync(buffer).ConfigureAwait(false)) > 0)
            {
                if (memory.Length + read > MaxDevMediaBytes) return Stream.Null;
                memory.Write(buffer, 0, read);
            }
            var bytes = memory.ToArray();
            return Services.PublicImageCache.ValidRaster(mime, bytes) ? new MemoryStream(bytes, writable: false) : Stream.Null;
        }
        catch (Exception)
        {
            return Stream.Null;
        }
    });
#endif
    private sealed class MobilePage : ContentPage
    {
        protected override bool OnBackButtonPressed() => NativeEvents.TryBack() || base.OnBackButtonPressed();
    }
}
