#if ELVORYSA_FIREBASE
using Plugin.FirebasePushNotifications;
#endif
using Elvorysa.ApiClient;
using Elvorysa.Mobile.Authentication;
using Elvorysa.Mobile.Configuration;
using Elvorysa.Mobile.Services;
using Microsoft.Extensions.DependencyInjection;
using Elvorysa.Mobile.State;

namespace Elvorysa.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder().UseMauiApp<App>();
        builder.Services.AddMauiBlazorWebView();
#if ELVORYSA_FIREBASE
        builder.UseFirebasePushNotifications();
#endif
        builder.Services.AddSingleton<BiometricRestore>();
        builder.Services.AddSingleton<DevicePushNotifications>();
        var settings = ApiConfiguration.Load();
        builder.Services.AddSingleton(settings);
        builder.Services.AddHttpClient("PublicCatalogImages",c=>c.Timeout=TimeSpan.FromSeconds(20))
            .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false});
        builder.Services.AddSingleton(sp=>new PublicImageCache(sp.GetRequiredService<IHttpClientFactory>().CreateClient("PublicCatalogImages"),
            settings.BaseAddress,Path.Combine(Microsoft.Maui.Storage.FileSystem.CacheDirectory,"elvorysa-media-v1"),
            ()=>Microsoft.Maui.Networking.Connectivity.Current.NetworkAccess==Microsoft.Maui.Networking.NetworkAccess.Internet,
            sp.GetRequiredService<TimeProvider>()));
        builder.Services.AddSingleton(sp => new PublicCatalogCache(
            Path.Combine(Microsoft.Maui.Storage.FileSystem.CacheDirectory, "elvorysa-public-v1"),
            settings.BaseAddress.AbsoluteUri,
            () => Microsoft.Maui.Networking.Connectivity.Current.NetworkAccess == Microsoft.Maui.Networking.NetworkAccess.Internet,
            sp.GetRequiredService<TimeProvider>()));
        void Configure(HttpClient client)
        {
            client.BaseAddress = settings.BaseAddress;
            client.Timeout = TimeSpan.FromSeconds(30);
        }
        builder.Services.AddHttpClient<AuthApiClient>(Configure)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        builder.Services.AddHttpClient<ICustomerApi, CustomerApi>(Configure)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        builder.Services.AddHttpClient<ICatalogApi, CatalogApi>(Configure)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        builder.Services.AddHttpClient<AccountApi>(Configure)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        builder.Services.AddHttpClient<CheckoutApi>(Configure)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        builder.Services.AddHttpClient<FulfillmentApi>(Configure)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        builder.Services.AddHttpClient<PushRegistrationApi>(Configure)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
        builder.Services.AddHttpClient<MobileRazorpayApi>(Configure)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
#if ELVORYSA_NATIVE_RAZORPAY_TEST && ANDROID
        builder.Services.AddSingleton<INativeRazorpayCheckout, AndroidRazorpayCheckout>();
#endif
#if ELVORYSA_NATIVE_RAZORPAY_IOS_TEST && IOS
        builder.Services.AddSingleton<INativeRazorpayCheckout, IosRazorpayCheckout>();
#endif
        builder.Services.AddSingleton<NativeRazorpayCoordinator>();
        builder.Services.AddSingleton<GuestBag>();
        builder.Services.AddSingleton<CatalogState>();
        builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
        builder.Services.AddSingleton<IRefreshCredentialStore, SecureRefreshCredentialStore>();
        builder.Services.AddSingleton<CustomerSession>();
        builder.Services.AddSingleton<ISessionIdentitySource>(sp => sp.GetRequiredService<CustomerSession>());
        builder.Services.AddSingleton<ShoppingState>();
        return builder.Build();
    }
}
