using Elvorysa.Application.Catalog;
using Elvorysa.Api.Auth;
using Elvorysa.Api.Catalog;
using Elvorysa.Api.Inventory;
using Elvorysa.Api.Payments;
using Elvorysa.Application.Payments;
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
builder.Services.AddElvorysaAuth(builder.Configuration);
builder.Services.AddOpenApi();
builder.Services.AddDbContext<ElvorysaDbContext>(o=>o.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")??"Host=localhost;Port=5432;Database=elvorysa_db;Username=postgres").UseSnakeCaseNamingConvention());
builder.Services.AddScoped<ICatalogReader,CatalogReader>();
builder.Services.AddScoped<ICatalogManagement,CatalogManagementService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddSingleton<IGatewaySecretProtector,GatewaySecretProtector>();
builder.Services.AddScoped<RazorpayConfigurationStore>();
builder.Services.AddScoped<IRazorpayConfigurationStore>(sp => sp.GetRequiredService<RazorpayConfigurationStore>());
builder.Services.AddScoped<IRazorpayCredentialReader>(sp => sp.GetRequiredService<RazorpayConfigurationStore>());
builder.Services.AddScoped<IRazorpayWebhookInbox,RazorpayWebhookInbox>();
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
            await context.Response.WriteAsJsonAsync(new MessageResponse("HTTPS is required."));
            return;
        }
    }
    await next(context);
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
if(app.Environment.IsDevelopment())app.MapOpenApi().AllowAnonymous();
var api=app.MapGroup("/api/v1");
api.MapElvorysaAuth();
api.MapCatalogManagement();
api.MapInventoryManagement();
api.MapGatewayConfiguration();
api.MapRazorpayWebhooks();
api.MapGet("/health",()=>new ApiHealth("Healthy","Elvorysa.Api")).AllowAnonymous();
api.MapGet("/categories",(ICatalogReader r,CancellationToken ct)=>r.CategoriesAsync(ct)).AllowAnonymous();
api.MapGet("/brands",(ICatalogReader r,CancellationToken ct)=>r.BrandsAsync(ct)).AllowAnonymous();
api.MapGet("/products",async (string? q,int? page,int? pageSize,Guid? brandId,Guid? categoryId,decimal? minPrice,decimal? maxPrice,IValidator<ProductSearch> validator,ISender sender,CancellationToken ct)=>{
    var request=new ProductSearch(q,page??1,pageSize??24,brandId,categoryId,minPrice,maxPrice);
    var result=await validator.ValidateAsync(request,ct);
    if(!result.IsValid)return (IResult)Results.ValidationProblem(result.Errors.GroupBy(e=>e.PropertyName).ToDictionary(g=>g.Key,g=>g.Select(e=>e.ErrorMessage).ToArray()));
    return Results.Ok(await sender.Send(new ListProductsQuery(request),ct));
}).AllowAnonymous();
app.Run();
public partial class Program {}
