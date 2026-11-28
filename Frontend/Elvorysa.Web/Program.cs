using Elvorysa.Web.Components;
using Elvorysa.ApiClient;
using GlowBeauty.Components;
using GlowBeauty.Models;
using Elvorysa.Web.Security;

var builder=WebApplication.CreateBuilder(args);
builder.Services.AddRazorComponents().AddInteractiveServerComponents().AddInteractiveWebAssemblyComponents();
builder.Services.AddSingleton<WebSessions>();
builder.Services.AddHttpClient("BackendBff", client => client.BaseAddress = new Uri(builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5081/"))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
builder.Services.AddScoped<UiApi>();
builder.Services.AddScoped<UiSession>();
builder.Services.AddScoped(_=>new HttpClient{BaseAddress=new Uri(builder.Configuration["Api:BaseUrl"]??"http://localhost:5081/")});
builder.Services.AddScoped<ElvorysaClient>();
        builder.Services.AddScoped<AuthApiClient>();
        builder.Services.AddScoped<CatalogAdminApiClient>();
        builder.Services.AddScoped<InventoryAdminApiClient>();
        builder.Services.AddScoped<RazorpayPaymentApiClient>();
var app=builder.Build();
if(!app.Environment.IsDevelopment()){app.UseExceptionHandler("/error");app.UseHsts();}
app.UseAntiforgery();
app.MapStaticAssets();
app.MapWebSessions();
app.MapGet("/uploads/catalog-demo/{file}",async Task<IResult> (string file,IHttpClientFactory factory,HttpContext context,CancellationToken ct)=>
{
    if(!System.Text.RegularExpressions.Regex.IsMatch(file,@"^(serum|lipstick|cream|oil|perfume|wash|sunscreen|blush|clarify|cleanser|baby|sponge)\.svg$"))return Results.NotFound();
    using var client=factory.CreateClient("BackendBff");
    using var response=await client.GetAsync("uploads/catalog-demo/"+file,HttpCompletionOption.ResponseHeadersRead,ct);
    if(!response.IsSuccessStatusCode||response.Content.Headers.ContentType?.MediaType!="image/svg+xml"||response.Content.Headers.ContentLength is >65536)return Results.NotFound();
    await using var stream=await response.Content.ReadAsStreamAsync(ct);
    using var buffer=new MemoryStream();var chunk=new byte[4096];int n;
    while((n=await stream.ReadAsync(chunk.AsMemory(),ct))!=0){if(buffer.Length+n>65536)return Results.NotFound();await buffer.WriteAsync(chunk.AsMemory(0,n),ct);}
    context.Response.Headers["X-Content-Type-Options"]="nosniff";
    context.Response.Headers["Content-Security-Policy"]="default-src 'none'; sandbox";
    return Results.File(buffer.ToArray(),"image/svg+xml");
});
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(Routes).Assembly);
app.Run();
