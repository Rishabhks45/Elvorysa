#region Usings
using System.Security.Cryptography;
using System.Text;
using Elvorysa.Api.Account;
using Elvorysa.Api.Auth;
using Elvorysa.Api.Content;
using Elvorysa.Api.Finance;
using Elvorysa.Api.Middleware;
using Elvorysa.Api.Payments;
using Elvorysa.Api.Settings;
using Elvorysa.Application.Auth;
using Elvorysa.Application.Catalog;
using Elvorysa.Application.Content;
using Elvorysa.Application.Finance;
using Elvorysa.Application.Inventory;
using Elvorysa.Application.Marketing;
using Elvorysa.Application.Payments;
using Elvorysa.Application.Rewards;
using Elvorysa.Application.Settings;
using Elvorysa.Contracts;
using Elvorysa.Infrastructure.Payments;
using Elvorysa.Persistence;
using Elvorysa.Persistence.Auth;
using Elvorysa.Persistence.Catalog;
using Elvorysa.Persistence.Content;
using Elvorysa.Persistence.Finance;
using Elvorysa.Persistence.Inventory;
using Elvorysa.Persistence.Marketing;
using Elvorysa.Persistence.Payments;
using Elvorysa.Persistence.Rewards;
using Elvorysa.Persistence.Settings;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Serilog;
#endregion

namespace Elvorysa.Api;

public sealed class Startup(IConfiguration configuration)
{
    #region Properties
    public IConfiguration Configuration { get; } = configuration;
    #endregion

    #region ConfigureServices
    public void ConfigureServices(IServiceCollection services)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<ApiExceptionHandler>();
        ConfigureControllers(services);

        services.AddElvorysaAuth(Configuration);
        services.AddOpenApi();

        ConfigureOptions(services);
        ConfigureDatabaseAndPayments(services);
        ConfigureApplicationServices(services);
        ConfigureValidators(services);

        services.AddMediatR(x => x.RegisterServicesFromAssemblyContaining<ListProductsQuery>());
        ConfigureCors(services);
    }

    private void ConfigureOptions(IServiceCollection services)
    {
        services.Configure<EmailNotificationOptions>(Configuration.GetSection("EmailNotifications"));
        services.Configure<FirebasePushOptions>(Configuration.GetSection("PushNotifications"));
        services.PostConfigure<EmailNotificationOptions>(o =>
        {
            if (string.IsNullOrWhiteSpace(o.StoreOrigin))
                o.StoreOrigin = Configuration["Web:BaseUrl"] ?? Configuration["BaseUrl"] ?? "";
        });
        services.Configure<GstInvoiceOptions>(Configuration.GetSection("GstInvoices"));
        services.Configure<RewardsEngineOptions>(Configuration.GetSection("RewardsEngine"));
        services.Configure<RazorpayCheckoutOptions>(Configuration.GetSection("RazorpayCheckout"));
    }

    private static void ConfigureControllers(IServiceCollection services)
    {
        services.AddControllers().ConfigureApiBehaviorOptions(options =>
        {
            options.InvalidModelStateResponseFactory = context => new BadRequestObjectResult(
                ApiResponse<object>.Fail("Validation failed.", context.ModelState.Where(x => x.Value?.Errors.Count > 0)
                    .ToDictionary(x => x.Key, x => x.Value!.Errors.Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage).ToArray())));
            options.SuppressMapClientErrors = true;
        });
    }

    private void ConfigureDatabaseAndPayments(IServiceCollection services)
    {
        services.AddDbContext<ElvorysaDbContext>(o => o
            .UseNpgsql(Configuration.GetConnectionString("DefaultConnection") ?? "Host=localhost;Port=5432;Database=elvorysa_db;Username=postgres")
            .UseSnakeCaseNamingConvention());

        services.AddSingleton<IGatewaySecretProtector, GatewaySecretProtector>();
        services.AddScoped<RazorpayConfigurationStore>();
        services.AddScoped<IRazorpayConfigurationStore>(sp => sp.GetRequiredService<RazorpayConfigurationStore>());
        services.AddScoped<IRazorpayCredentialReader>(sp => sp.GetRequiredService<RazorpayConfigurationStore>());
        services.AddScoped<IRazorpayWebhookInbox, RazorpayWebhookInbox>();
        services.AddHttpClient<IRazorpayApi, RazorpayApi>(c => c.Timeout = TimeSpan.FromSeconds(20))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });

        services.AddScoped<RazorpayPayments>();
        services.AddScoped<IRazorpayPayments>(sp => sp.GetRequiredService<RazorpayPayments>());
        services.AddScoped<IRazorpayRefunds>(sp => sp.GetRequiredService<RazorpayPayments>());
        services.AddScoped<IPaymentMaintenanceReader, PaymentMaintenanceReader>();
    }

    private static void ConfigureApplicationServices(IServiceCollection services)
    {
        services.AddSingleton<IEmailNotificationTransport,SmtpEmailNotificationTransport>();
        services.AddScoped<EmailNotificationService>();
        services.AddScoped<IEmailNotificationAdmin>(sp => sp.GetRequiredService<EmailNotificationService>());
        services.AddHostedService<EmailNotificationWorker>();
        services.AddScoped<IPushDevices, PushDeviceService>();
        services.AddHttpClient("ElvorysaFirebase",c=>c.Timeout=TimeSpan.FromSeconds(20))
            .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false});
        services.AddHostedService<FirebasePushWorker>();

        services.AddScoped<LoyaltyLots>();
        services.AddHostedService<LoyaltyExpiryWorker>();
        services.AddHostedService<RazorpayReconciliationWorker>();
        services.AddHostedService<UnpaidOrderExpiryWorker>();

        services.AddSingleton<IGstInvoicePdfRenderer, GstInvoicePdfRenderer>();
        services.AddScoped<IGstInvoices, GstInvoiceService>();
        services.AddHostedService<GstInvoiceIssuanceWorker>();
        services.AddScoped<IRewardsService, RewardsService>();
        services.AddScoped<IStoreSettingsService, StoreSettingsService>();
        services.AddScoped<IFinanceReader, FinanceReader>();
        services.AddScoped<IMarketingService, MarketingService>();

        services.AddScoped<ICmsService, CmsService>();
        services.AddSingleton<ICmsImageStore, CmsImageStore>();

        services.AddScoped<ICatalogReader, CatalogReader>();
        services.AddScoped<ICatalogManagement, CatalogManagementService>();
        services.AddScoped<ICustomerAccount, CustomerAccountService>();
        services.AddSingleton<ICustomerAvatarStore, AvatarStore>();

        services.AddScoped<InventoryService>();
        services.AddScoped<IInventoryManagement>(sp => sp.GetRequiredService<InventoryService>());
        services.AddScoped<IOrderStockService>(sp => sp.GetRequiredService<InventoryService>());

        services.AddScoped<ICheckoutService, CheckoutService>();
        services.AddScoped<IStoreConfiguration, StoreConfiguration>();
        services.AddScoped<IShoppingService, ShoppingService>();
        services.AddScoped<IFulfillmentService, FulfillmentService>();
    }

    private void ConfigureCors(IServiceCollection services)
    {
        var configured = Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        var baseOrigin = Configuration["Web:BaseUrl"] ?? Configuration["BaseUrl"];
        var origins = string.IsNullOrWhiteSpace(baseOrigin)
            ? configured
            : configured.Append(baseOrigin.TrimEnd('/')).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        services.AddCors(options => options.AddPolicy("Web", policy => policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod()));
    }
    #endregion

    #region Validators
    private static void ConfigureValidators(IServiceCollection services)
    {
        services.AddScoped<IValidator<RewardsSearch>, RewardsSearchValidator>();
        services.AddScoped<IValidator<LoyaltyAdjustmentRequest>, LoyaltyAdjustmentValidator>();
        services.AddScoped<IValidator<WalletAdjustmentRequest>, WalletAdjustmentValidator>();
        services.AddScoped<IValidator<IssueGiftCardRequest>, IssueGiftCardValidator>();
        services.AddScoped<IValidator<BusinessSettingsInput>, BusinessSettingsValidator>();
        services.AddScoped<IValidator<SeoSettingsInput>, SeoSettingsValidator>();
        services.AddScoped<IValidator<NotificationTemplateSearch>, NotificationTemplateSearchValidator>();
        services.AddScoped<IValidator<NotificationTemplateInput>, NotificationTemplateValidator>();
        services.AddScoped<IValidator<FinanceSearch>, FinanceSearchValidator>();
        services.AddScoped<IValidator<MarketingSearch>, MarketingSearchValidator>();
        services.AddScoped<IValidator<CouponInput>, CouponInputValidator>();
        services.AddScoped<IValidator<BundleInput>, BundleInputValidator>();
        services.AddScoped<IValidator<ReviewInput>, ReviewInputValidator>();
        services.AddScoped<IValidator<ReviewStatusInput>, ReviewStatusValidator>();
        services.AddScoped<IValidator<CmsSearch>, CmsSearchValidator>();
        services.AddScoped<IValidator<CmsMediaUpload>, CmsMediaUploadValidator>();
        services.AddScoped<IValidator<CmsBannerInput>, CmsBannerValidator>();
        services.AddScoped<IValidator<CmsCollectionInput>, CmsCollectionValidator>();
        services.AddScoped<IValidator<CmsSectionInput>, CmsSectionValidator>();
        services.AddScoped<IValidator<InventorySearch>, InventorySearchValidator>();
        services.AddScoped<IValidator<StockHistorySearch>, StockHistorySearchValidator>();
        services.AddScoped<IValidator<StockAdjustmentRequest>, StockAdjustmentValidator>();
        services.AddScoped<IValidator<StockThresholdRequest>, StockThresholdValidator>();
        services.AddScoped<IValidator<CatalogAdminSearch>, AdminCatalogSearchValidator>();
        services.AddScoped<IValidator<ProductSearch>, ProductSearchValidator>();
    }
    #endregion

    #region Middleware Pipeline
    public void Configure(WebApplication app)
    {
        app.UseExceptionHandler();
        ConfigureStaticImages(app);
        ConfigureApiStatusCodes(app);

        app.UseSerilogRequestLogging();
        app.UseRouting();
        app.UseCors("Web");
        UseAuthTransportSecurity(app);

        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        if (app.Environment.IsDevelopment())
            app.MapOpenApi().AllowAnonymous();
        app.MapControllers();
    }

    private static void ConfigureStaticImages(WebApplication app)
    {
        var productImageRoot = Path.Combine(app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot"), "uploads", "products");
        UseSafeImageStaticFiles(app, productImageRoot, "/uploads/products", "public,max-age=86400");

        var cmsImageRoot = Path.Combine(app.Environment.ContentRootPath, "App_Data", "uploads", "cms");
        Directory.CreateDirectory(cmsImageRoot);
        UseSafeImageStaticFiles(app, cmsImageRoot, "/uploads/cms", "public,max-age=3600");
    }

    private static void UseSafeImageStaticFiles(IApplicationBuilder app, string root, string requestPath, string? cacheControl = null)
    {
        if (!Directory.Exists(root))
            return;

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(root),
            ContentTypeProvider = new FileExtensionContentTypeProvider { Mappings = { [".webp"] = "image/webp" } },
            RequestPath = requestPath,
            OnPrepareResponse = ctx =>
            {
                ctx.Context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                ctx.Context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; sandbox";
                if (!string.IsNullOrEmpty(cacheControl))
                    ctx.Context.Response.Headers["Cache-Control"] = cacheControl;
            }
        });
    }

    private static void ConfigureApiStatusCodes(IApplicationBuilder app)
    {
        app.UseStatusCodePages(async context =>
        {
            var response = context.HttpContext.Response;
            if (!context.HttpContext.Request.Path.StartsWithSegments("/api/v1"))
                return;

            var message = response.StatusCode switch
            {
                400 => "Invalid request.",
                401 => "Authentication required.",
                403 => "Access denied.",
                404 => "Resource not found.",
                405 => "Method not allowed.",
                413 => "Request too large.",
                415 => "Unsupported media type.",
                429 => "Too many requests.",
                _ => "Request failed."
            };
            await response.WriteAsJsonAsync(ApiResponse<object>.Fail(message));
        });
    }

    private static void UseAuthTransportSecurity(WebApplication app)
    {
        app.Use(async (context, next) =>
        {
            var isAuth = context.Request.Path.StartsWithSegments("/api/v1/auth") ||
                context.Request.Path.StartsWithSegments("/api/v1/admin");
            if (isAuth || context.Request.Headers.ContainsKey("Authorization"))
            {
                context.Response.Headers.CacheControl = "no-store";
                if (!app.Environment.IsDevelopment() && !context.Request.IsHttps && !Elvorysa.Api.Auth.TrustedBffProxy.IsAuthorized(context.Request, app.Configuration))
                {
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("HTTPS is required."));
                    return;
                }
            }
            await next(context);
        });
    }
    #endregion
}
