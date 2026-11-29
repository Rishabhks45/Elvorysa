using Elvorysa.Application.Catalog;
using Elvorysa.Api.Auth;
using Elvorysa.Application.Payments;
using Elvorysa.Api.Middleware;
using Microsoft.AspNetCore.Mvc;
using Elvorysa.Infrastructure.Payments;
using Elvorysa.Persistence.Payments;
using Elvorysa.Application.Inventory;
using Elvorysa.Persistence.Inventory;
using Elvorysa.Persistence.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Persistence;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Serilog;
var bootstrap = args.Contains("--bootstrap-admin", StringComparer.Ordinal);
var seedDemo = args.Contains("--seed-demo-catalog", StringComparer.Ordinal);
if(bootstrap&&seedDemo)throw new InvalidOperationException("Choose one CLI operation.");
var builder=WebApplication.CreateBuilder(args.Where(x => x != "--bootstrap-admin" && x != "--seed-demo-catalog").ToArray());
builder.Host.UseSerilog((context,services,log)=>log.ReadFrom.Configuration(context.Configuration).WriteTo.Console());
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddControllers().ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(
        ApiResponse<object>.Fail("Validation failed.", context.ModelState.Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(x => x.Key, x => x.Value!.Errors.Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage).ToArray())));
    options.SuppressMapClientErrors = true;
});
builder.Services.AddElvorysaAuth(builder.Configuration);
builder.Services.AddOpenApi();
builder.Services.AddDbContext<ElvorysaDbContext>(o=>o.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")??"Host=localhost;Port=5432;Database=elvorysa_db;Username=postgres").UseSnakeCaseNamingConvention());
builder.Services.AddScoped<ICatalogReader,CatalogReader>();
builder.Services.AddScoped<Elvorysa.Application.Auth.ICustomerAccount,Elvorysa.Persistence.Auth.CustomerAccountService>();
builder.Services.AddSingleton<Elvorysa.Api.Account.AvatarStore>();
builder.Services.AddScoped<ICatalogManagement,CatalogManagementService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddSingleton<IGatewaySecretProtector,GatewaySecretProtector>();
builder.Services.AddScoped<RazorpayConfigurationStore>();
builder.Services.AddScoped<IRazorpayConfigurationStore>(sp => sp.GetRequiredService<RazorpayConfigurationStore>());
builder.Services.AddScoped<IRazorpayCredentialReader>(sp => sp.GetRequiredService<RazorpayConfigurationStore>());
builder.Services.AddScoped<IRazorpayWebhookInbox,RazorpayWebhookInbox>();
builder.Services.Configure<RazorpayCheckoutOptions>(builder.Configuration.GetSection("RazorpayCheckout"));
builder.Services.AddHttpClient<IRazorpayApi,RazorpayApi>(c=>c.Timeout=TimeSpan.FromSeconds(20))
    .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false});
builder.Services.AddScoped<RazorpayPayments>();
builder.Services.AddScoped<IRazorpayPayments>(sp=>sp.GetRequiredService<RazorpayPayments>());
builder.Services.AddScoped<IRazorpayRefunds>(sp=>sp.GetRequiredService<RazorpayPayments>());
builder.Services.AddHostedService<Elvorysa.Api.Payments.RazorpayReconciliationWorker>();
builder.Services.AddScoped<ICheckoutService,CheckoutService>();
builder.Services.AddScoped<IStoreConfiguration,StoreConfiguration>();
builder.Services.AddScoped<IShoppingService,ShoppingService>();
builder.Services.AddScoped<IFulfillmentService,FulfillmentService>();
builder.Services.AddHostedService<Elvorysa.Api.Payments.UnpaidOrderExpiryWorker>();
builder.Services.AddScoped<IInventoryManagement>(sp => sp.GetRequiredService<InventoryService>());
builder.Services.AddScoped<IOrderStockService>(sp => sp.GetRequiredService<InventoryService>());
builder.Services.AddScoped<IValidator<InventorySearch>,InventorySearchValidator>();
builder.Services.AddScoped<IValidator<StockHistorySearch>,StockHistorySearchValidator>();
builder.Services.AddScoped<IValidator<StockAdjustmentRequest>,StockAdjustmentValidator>();
builder.Services.AddScoped<IValidator<StockThresholdRequest>,StockThresholdValidator>();
builder.Services.AddScoped<IValidator<CatalogAdminSearch>,AdminCatalogSearchValidator>();
builder.Services.AddScoped<IValidator<ProductSearch>,ProductSearchValidator>();
builder.Services.AddMediatR(x=>x.RegisterServicesFromAssemblyContaining<ListProductsQuery>());
var origins=builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()??[];
builder.Services.AddCors(options=>options.AddPolicy("Web",policy=>policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));
var app=builder.Build();
if (bootstrap)
{
    await AdminBootstrap.RunAsync(app.Services, app.Configuration);
    return;
}
if(seedDemo)
{
    await Elvorysa.Api.Catalog.DemoCatalogSeeder.RunAsync(app.Services,app.Environment,app.Configuration);
    return;
}
app.UseExceptionHandler();
var demoImageRoot=Path.Combine(app.Environment.WebRootPath??Path.Combine(app.Environment.ContentRootPath,"wwwroot"),"uploads","catalog-demo");
// Existing demo catalog records keep their original URLs. Only known bundled
// image names can resolve to a newer photographic WebP; no database rewrite.
var photoDemoNames = new HashSet<string>(StringComparer.Ordinal)
{
    "serum", "lipstick", "cream", "oil", "perfume", "wash", "sunscreen",
    "blush", "clarify", "cleanser", "baby", "sponge"
};
app.Use(async (context, next) =>
{
    var original = context.Request.Path;
    if ((HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method))
        && original.StartsWithSegments("/uploads/catalog-demo", out var rest))
    {
        var path = rest.Value ?? "";
        if (path.StartsWith('/') && path.EndsWith(".svg", StringComparison.Ordinal))
        {
            var name = path[1..^4];
            if (photoDemoNames.Contains(name) && File.Exists(Path.Combine(demoImageRoot, name + ".webp")))
                context.Request.Path = "/uploads/catalog-demo/" + name + ".webp";
        }
    }
    try { await next(context); }
    finally { context.Request.Path = original; }
});
if(Directory.Exists(demoImageRoot))
    app.UseStaticFiles(new StaticFileOptions { FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(demoImageRoot), ContentTypeProvider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider { Mappings = { [".webp"] = "image/webp" } }, RequestPath="/uploads/catalog-demo", OnPrepareResponse=ctx=> {ctx.Context.Response.Headers["X-Content-Type-Options"]="nosniff";ctx.Context.Response.Headers["Content-Security-Policy"]="default-src 'none'; sandbox";} });
app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    if (!context.HttpContext.Request.Path.StartsWithSegments("/api/v1")) return;
    var message = response.StatusCode switch
    {
        400 => "Invalid request.", 401 => "Authentication required.", 403 => "Access denied.",
        404 => "Resource not found.", 405 => "Method not allowed.", 413 => "Request too large.",
        415 => "Unsupported media type.", 429 => "Too many requests.", _ => "Request failed."
    };
    await response.WriteAsJsonAsync(ApiResponse<object>.Fail(message));
});
app.UseSerilogRequestLogging();
app.UseRouting();
app.UseCors("Web");
app.Use(async (context, next) =>
{
    var isAuth = context.Request.Path.StartsWithSegments("/api/v1/auth") ||
        context.Request.Path.StartsWithSegments("/api/v1/admin");
    if (isAuth || context.Request.Headers.ContainsKey("Authorization"))
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!app.Environment.IsDevelopment() && !context.Request.IsHttps)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("HTTPS is required."));
            return;
        }
    }
    await next(context);
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
if(app.Environment.IsDevelopment())app.MapOpenApi().AllowAnonymous();
app.MapControllers();
app.Run();
public partial class Program {}
