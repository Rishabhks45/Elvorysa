using Elvorysa.ApiClient;
using Microsoft.Extensions.DependencyInjection;
namespace Elvorysa.Mobile;
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder=MauiApp.CreateBuilder().UseMauiApp<App>();
        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddSingleton(new HttpClient{BaseAddress=new Uri("https://api.elvorysa.com/")});
        builder.Services.AddScoped<ElvorysaClient>();
        builder.Services.AddScoped<AuthApiClient>();
        builder.Services.AddScoped<CatalogAdminApiClient>();
        builder.Services.AddScoped<InventoryAdminApiClient>();
        builder.Services.AddScoped<RazorpayPaymentApiClient>();
        return builder.Build();
    }
}
