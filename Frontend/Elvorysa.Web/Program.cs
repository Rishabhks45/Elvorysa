using Elvorysa.Web.Components;
using Elvorysa.ApiClient;
using GlowBeauty.Components;
using GlowBeauty.Models;

var builder=WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents().AddInteractiveWebAssemblyComponents();
builder.Services.AddScoped<CatalogManagement>();
builder.Services.AddScoped<ShopState>();
builder.Services.AddScoped<PortalState>();
builder.Services.AddScoped(_=>new HttpClient{BaseAddress=new Uri(builder.Configuration["Api:BaseUrl"]??"http://localhost:5081/")});
builder.Services.AddScoped<ElvorysaClient>();
        builder.Services.AddScoped<AuthApiClient>();
        builder.Services.AddScoped<CatalogAdminApiClient>();
        builder.Services.AddScoped<InventoryAdminApiClient>();
var app=builder.Build();
if(!app.Environment.IsDevelopment()){app.UseExceptionHandler("/error");app.UseHsts();}
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Routes).Assembly);
app.Run();
