using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;
using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using Elvorysa.Infrastructure.Auth;
using Elvorysa.Persistence.Auth;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Elvorysa.Api.Auth;

public static class AuthSetup
{
    public const string PublicAuthLimit = "public-auth";
    public const string ResetLimit = "password-reset";
    public static IServiceCollection AddElvorysaAuth(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<JwtSettings>().Bind(config.GetSection("Jwt"))
            .Validate(x => JwtSettings.HasValidKey(x.SigningKey), "Jwt:SigningKey must be a base64 random key of at least 32 bytes.")
            .Validate(x => !string.IsNullOrWhiteSpace(x.Issuer) && !string.IsNullOrWhiteSpace(x.Audience)
                && x.AccessTokenMinutes is >= 5 and <= 30 && x.RefreshTokenDays is >= 1 and <= 30, "Invalid JWT lifetime, issuer or audience.")
            .ValidateOnStart();
        services.Configure<SmtpResetOptions>(config.GetSection("SmtpReset"));
        services.PostConfigure<SmtpResetOptions>(o =>
        {
            if (string.IsNullOrWhiteSpace(o.BaseUrl))
                o.BaseUrl = config["Web:BaseUrl"] ?? config["BaseUrl"] ?? "";
        });
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddSingleton<IAuthTokenIssuer, JwtTokenIssuer>();
        services.AddSingleton<IPasswordResetSender, SmtpPasswordResetSender>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton<IEmailVerificationSender,SmtpEmailVerificationSender>();
        services.AddScoped<IEmailVerificationService,EmailVerificationService>();
        services.AddScoped<IAdminUserManagement, AdminUserManagementService>();
        services.AddScoped<IValidator<AdminUserSearch>, AdminUserSearchValidator>();
        services.AddScoped<IValidator<CreateBackofficeRequest>, CreateBackofficeValidator>();
        services.AddScoped<IValidator<ActivityLogSearch>, ActivityLogSearchValidator>();
        services.AddScoped<IValidator<RegisterRequest>, RegisterValidator>();
        services.AddScoped<IValidator<LoginRequest>, LoginValidator>();
        services.AddScoped<IValidator<RefreshTokenRequest>, RefreshValidator>();
        services.AddScoped<IValidator<ForgotPasswordRequest>, ForgotPasswordValidator>();
        services.AddScoped<IValidator<ResetPasswordRequest>, ResetPasswordValidator>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((o, settings) =>
            {
                var jwt = settings.Value;
                o.MapInboundClaims = false;
                o.IncludeErrorDetails = false;
                o.SaveToken = false;
                o.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true, ValidIssuer = jwt.Issuer,
                    ValidateAudience = true, ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true, RequireSignedTokens = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(jwt.SigningKey)),
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    ValidateLifetime = true, RequireExpirationTime = true,
                    ClockSkew = TimeSpan.FromSeconds(15),
                    NameClaimType = JwtRegisteredClaimNames.Sub, RoleClaimType = "role"
                };
                o.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var principal = context.Principal;
                        if (!Guid.TryParse(principal?.FindFirst("sub")?.Value, out var uid) ||
                            !Guid.TryParse(principal?.FindFirst("sid")?.Value, out var sid) ||
                            principal?.FindFirst("role")?.Value is not { } role ||
                            !bool.TryParse(principal.FindFirst("email_verified")?.Value, out var verified))
                        { context.Fail("Invalid session."); return; }
                        var auth = context.HttpContext.RequestServices.GetRequiredService<IAuthService>();
                        if (!await auth.ValidateSessionAsync(uid, sid, role, verified, context.HttpContext.RequestAborted))
                            context.Fail("Invalid session.");
                    }
                };
            });
        services.AddAuthorization(o =>
        {
            // New endpoints are authenticated unless explicitly public.
            o.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
            o.AddPolicy(AuthPolicies.AdminOnly, p => p.RequireAuthenticatedUser().RequireRole(nameof(UserRole.Admin)));
            o.AddPolicy(AuthPolicies.StaffOnly, p => p.RequireAuthenticatedUser().RequireRole(nameof(UserRole.Admin), nameof(UserRole.BackofficeUser)));
            o.AddPolicy(AuthPolicies.CustomerOnly, p => p.RequireAuthenticatedUser().RequireRole(nameof(UserRole.Customer)));
            o.AddPolicy(AuthPolicies.VerifiedCustomer, p => p.RequireAuthenticatedUser().RequireRole(nameof(UserRole.Customer)).RequireClaim("email_verified", "true"));
        });
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy(PublicAuthLimit, context => Limit(context, 30));
            o.AddPolicy(ResetLimit, context => Limit(context, 5));
            o.OnRejected = async (context, ct) =>
            {
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
                    context.HttpContext.Response.Headers.RetryAfter = Math.Ceiling(retry.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
                await context.HttpContext.Response.WriteAsJsonAsync(ApiResponse<object>.Fail("Too many requests. Try again later."), ct);
            };
        });
        return services;
    }
    private static RateLimitPartition<string> Limit(HttpContext context, int count) =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = count, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true });
}
