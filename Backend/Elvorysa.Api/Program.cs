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
var builder=WebApplication.CreateBuilder(args.Where(x => x != "--bootstrap-admin").ToArray());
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
builder.Services.Configure<Elvorysa.Application.Settings.EmailNotificationOptions>(builder.Configuration.GetSection("EmailNotifications"));
builder.Services.AddScoped<Elvorysa.Persistence.Settings.EmailNotificationService>();
builder.Services.AddScoped<Elvorysa.Application.Settings.IEmailNotificationAdmin>(sp=>sp.GetRequiredService<Elvorysa.Persistence.Settings.EmailNotificationService>());
builder.Services.AddHostedService<Elvorysa.Api.Settings.EmailNotificationWorker>();
builder.Services.AddScoped<Elvorysa.Persistence.Rewards.LoyaltyLots>();
builder.Services.AddHostedService<Elvorysa.Api.Payments.LoyaltyExpiryWorker>();
builder.Services.Configure<Elvorysa.Application.Finance.GstInvoiceOptions>(builder.Configuration.GetSection("GstInvoices"));
builder.Services.AddSingleton<Elvorysa.Application.Finance.IGstInvoicePdfRenderer,Elvorysa.Api.Finance.GstInvoicePdfRenderer>();
builder.Services.AddScoped<Elvorysa.Application.Finance.IGstInvoices,Elvorysa.Persistence.Finance.GstInvoiceService>();
builder.Services.AddScoped<Elvorysa.Application.Rewards.IRewardsService,Elvorysa.Persistence.Rewards.RewardsService>();
builder.Services.AddScoped<IValidator<RewardsSearch>,Elvorysa.Application.Rewards.RewardsSearchValidator>();
builder.Services.AddScoped<IValidator<LoyaltyAdjustmentRequest>,Elvorysa.Application.Rewards.LoyaltyAdjustmentValidator>();
builder.Services.Configure<Elvorysa.Application.Rewards.RewardsEngineOptions>(builder.Configuration.GetSection("RewardsEngine"));
builder.Services.AddScoped<IValidator<WalletAdjustmentRequest>,Elvorysa.Application.Rewards.WalletAdjustmentValidator>();
builder.Services.AddScoped<IValidator<IssueGiftCardRequest>,Elvorysa.Application.Rewards.IssueGiftCardValidator>();
builder.Services.AddScoped<Elvorysa.Application.Settings.IStoreSettingsService,Elvorysa.Persistence.Settings.StoreSettingsService>();
builder.Services.AddScoped<IValidator<BusinessSettingsInput>,Elvorysa.Application.Settings.BusinessSettingsValidator>();
builder.Services.AddScoped<IValidator<SeoSettingsInput>,Elvorysa.Application.Settings.SeoSettingsValidator>();
builder.Services.AddScoped<IValidator<NotificationTemplateSearch>,Elvorysa.Application.Settings.NotificationTemplateSearchValidator>();
builder.Services.AddScoped<IValidator<NotificationTemplateInput>,Elvorysa.Application.Settings.NotificationTemplateValidator>();
builder.Services.AddScoped<Elvorysa.Application.Finance.IFinanceReader,Elvorysa.Persistence.Finance.FinanceReader>();
builder.Services.AddScoped<IValidator<FinanceSearch>,Elvorysa.Application.Finance.FinanceSearchValidator>();
builder.Services.AddScoped<Elvorysa.Application.Marketing.IMarketingService,Elvorysa.Persistence.Marketing.MarketingService>();
builder.Services.AddScoped<IValidator<MarketingSearch>,Elvorysa.Application.Marketing.MarketingSearchValidator>();
builder.Services.AddScoped<IValidator<CouponInput>,Elvorysa.Application.Marketing.CouponInputValidator>();
builder.Services.AddScoped<IValidator<BundleInput>,Elvorysa.Application.Marketing.BundleInputValidator>();
builder.Services.AddScoped<IValidator<ReviewInput>,Elvorysa.Application.Marketing.ReviewInputValidator>();
builder.Services.AddScoped<IValidator<ReviewStatusInput>,Elvorysa.Application.Marketing.ReviewStatusValidator>();
builder.Services.AddScoped<Elvorysa.Application.Content.ICmsService,Elvorysa.Persistence.Content.CmsService>();
builder.Services.AddSingleton<Elvorysa.Application.Content.ICmsImageStore,Elvorysa.Api.Content.CmsImageStore>();
builder.Services.AddScoped<IValidator<CmsSearch>,Elvorysa.Application.Content.CmsSearchValidator>();
builder.Services.AddScoped<IValidator<CmsMediaUpload>,Elvorysa.Application.Content.CmsMediaUploadValidator>();
builder.Services.AddScoped<IValidator<CmsBannerInput>,Elvorysa.Application.Content.CmsBannerValidator>();
builder.Services.AddScoped<IValidator<CmsCollectionInput>,Elvorysa.Application.Content.CmsCollectionValidator>();
builder.Services.AddScoped<IValidator<CmsSectionInput>,Elvorysa.Application.Content.CmsSectionValidator>();
builder.Services.AddDbContext<ElvorysaDbContext>(o=>o.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")??"Host=localhost;Port=5432;Database=elvorysa_db;Username=postgres").UseSnakeCaseNamingConvention());
builder.Services.AddScoped<ICatalogReader,CatalogReader>();
builder.Services.AddScoped<Elvorysa.Application.Auth.ICustomerAccount,Elvorysa.Persistence.Auth.CustomerAccountService>();
builder.Services.AddSingleton<Elvorysa.Application.Auth.ICustomerAvatarStore, Elvorysa.Api.Account.AvatarStore>();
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
builder.Services.AddScoped<IPaymentMaintenanceReader, PaymentMaintenanceReader>();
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
app.UseExceptionHandler();
void UseSafeImageStaticFiles(string root, string requestPath, string? cacheControl = null)
{
    if (!Directory.Exists(root)) return;
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(root),
        ContentTypeProvider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider { Mappings = { [".webp"] = "image/webp" } },
        RequestPath = requestPath,
        OnPrepareResponse = ctx =>
        {
            ctx.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            ctx.Context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
            if (!string.IsNullOrEmpty(cacheControl)) ctx.Context.Response.Headers["Cache-Control"] = cacheControl;
        }
    });
}
var productImageRoot = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "uploads", "products");
UseSafeImageStaticFiles(productImageRoot, "/uploads/products", "public,max-age=86400");
var cmsImageRoot=Path.Combine(app.Environment.ContentRootPath,"App_Data","uploads","cms");
Directory.CreateDirectory(cmsImageRoot);
UseSafeImageStaticFiles(cmsImageRoot,"/uploads/cms","public,max-age=3600");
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
static bool IsTrustedBffHttpsProxy(HttpRequest request, IConfiguration config)
{
    if (!string.Equals(config["TrustedBff:AllowHttp"], "true", StringComparison.OrdinalIgnoreCase))
        return false;
    var secret = config["TrustedBff:Secret"];
    if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
        return false;
    if (!string.Equals(request.Headers["X-Elvorysa-Forwarded-Proto"].ToString(), "https", StringComparison.OrdinalIgnoreCase))
        return false;
    var supplied = request.Headers["X-Elvorysa-Bff-Secret"].ToString();
    var expectedBytes = System.Text.Encoding.UTF8.GetBytes(secret);
    var suppliedBytes = System.Text.Encoding.UTF8.GetBytes(supplied);
    return expectedBytes.Length == suppliedBytes.Length &&
        System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(expectedBytes, suppliedBytes);
}
app.Use(async (context, next) =>
{
    var isAuth = context.Request.Path.StartsWithSegments("/api/v1/auth") ||
        context.Request.Path.StartsWithSegments("/api/v1/admin");
    if (isAuth || context.Request.Headers.ContainsKey("Authorization"))
    {
        context.Response.Headers.CacheControl = "no-store";
        if (!app.Environment.IsDevelopment() && !context.Request.IsHttps && !IsTrustedBffHttpsProxy(context.Request, app.Configuration))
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
