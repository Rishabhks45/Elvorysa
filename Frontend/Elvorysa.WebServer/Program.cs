using Elvorysa.ApiClient;
using Elvorysa.WebServer.Components;
using Elvorysa.WebServer.Models;
using Elvorysa.WebServer.Security;
using Elvorysa.WebServer.Services.Catalog;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DetailedErrors = builder.Environment.IsDevelopment();
    })
    .AddHubOptions(options =>
    {
        // UiApi returns JSON and PDF responses via browser fetch over JS interop, which can exceed SignalR's 32 KB default.
        options.MaximumReceiveMessageSize = 16 * 1024 * 1024;
    });

builder.Services.AddSingleton<WebSessions>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<PublicMasterCache>();

var bffSecret = builder.Configuration["Api:BffSecret"];
builder.Services.AddHttpClient("BackendBff", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5081/");
    if (!string.IsNullOrWhiteSpace(bffSecret))
        client.DefaultRequestHeaders.Add("X-Elvorysa-Bff-Secret", bffSecret);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });

builder.Services.AddScoped<UiApi>();
builder.Services.AddScoped<IPublicStoreReader, ServerPublicStoreReader>();
builder.Services.AddScoped<IPublicCatalogService, PublicCatalogService>();
builder.Services.AddScoped<UiSession>();
builder.Services.AddScoped<StorefrontSignIn>();
builder.Services.AddScoped<StorefrontToasts>();
builder.Services.AddScoped<Elvorysa.WebServer.Services.Orders.IOrderService, Elvorysa.WebServer.Services.Orders.OrderService>();
builder.Services.AddScoped<Elvorysa.WebServer.Services.Account.IAccountService, Elvorysa.WebServer.Services.Account.AccountService>();
builder.Services.AddScoped<Elvorysa.WebServer.Services.Account.IStaffProfileService, Elvorysa.WebServer.Services.Account.StaffProfileService>();
builder.Services.AddScoped<Elvorysa.WebServer.Services.Shopping.IShoppingService, Elvorysa.WebServer.Services.Shopping.ShoppingService>();
builder.Services.AddScoped<Elvorysa.WebServer.State.ShoppingState>();
builder.Services.AddScoped<Elvorysa.WebServer.Services.Notifications.IStaffNotificationService, Elvorysa.WebServer.Services.Notifications.StaffNotificationService>();
builder.Services.AddScoped<Elvorysa.WebServer.State.StaffNotificationState>();
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5081/") });
builder.Services.AddScoped<ElvorysaClient>();
builder.Services.AddScoped<AuthApiClient>();
builder.Services.AddScoped<CatalogAdminApiClient>();
builder.Services.AddScoped<InventoryAdminApiClient>();
builder.Services.AddScoped<RazorpayPaymentApiClient>();

var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.Use(async (context, next) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/.well-known") || path == "/robots.txt" || path == "/sitemap.xml" || path.StartsWithSegments("/ui-api")
        || path.StartsWithSegments("/api/v1/webhooks")
        || path.StartsWithSegments("/uploads")
        || path.StartsWithSegments("/account-avatar")
        || path.StartsWithSegments("/_framework")
        || path.StartsWithSegments("/images")
        || path.StartsWithSegments("/css")
        || path.StartsWithSegments("/js"))
    {
        if (context.Features.Get<Microsoft.AspNetCore.Diagnostics.IStatusCodePagesFeature>() is { } statusPages)
            statusPages.Enabled = false;
    }
    await next();
});

app.UseAntiforgery();
app.MapStaticAssets();
app.MapControllers();
app.MapGet("/.well-known/assetlinks.json", (IConfiguration config) =>
{
    var fingerprints=(config.GetSection("MobileLinks:AndroidFingerprints").Get<string[]>()??[])
        .Select(x=>x.Trim().ToUpperInvariant()).Distinct().ToArray();
    if(fingerprints.Length==0||fingerprints.Any(x=>!System.Text.RegularExpressions.Regex.IsMatch(x,"^(?:[0-9A-F]{2}:){31}[0-9A-F]{2}$")))
        return Results.NotFound();
    return Results.Json(new[]{new{relation=new[]{"delegate_permission/common.handle_all_urls"},
        target=new{ @namespace="android_app",package_name="com.elvorysa.mobile",sha256_cert_fingerprints=fingerprints}}});
}).AllowAnonymous();
app.MapGet("/.well-known/apple-app-site-association", (IConfiguration config) =>
{
    var team=config["MobileLinks:AppleTeamId"]?.Trim();
    if(string.IsNullOrEmpty(team)||!System.Text.RegularExpressions.Regex.IsMatch(team,"^[A-Z0-9]{10}$"))
        return Results.NotFound();
    return Results.Json(new{applinks=new{apps=Array.Empty<string>(),details=new[]{
        new{appID=team+".com.elvorysa.mobile",paths=new[]{"/product/*","/collections/*"}}}}});
}).AllowAnonymous();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
app.Run();
