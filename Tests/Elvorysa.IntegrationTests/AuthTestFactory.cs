using System.Security.Cryptography;
using Elvorysa.Api;
using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Elvorysa.IntegrationTests;

// In-memory auth double for testing HTTP routing, token signature and claims,
// validation and role policies. These tests do not exercise PostgreSQL.
public sealed class AuthTestFactory : WebApplicationFactory<Program>
{
    public static readonly Guid UserId = Guid.Parse("00000000-0000-4000-8000-000000000101");
    public static readonly Guid SessionId = Guid.Parse("00000000-0000-4000-8000-000000000102");
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:SigningKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            ["SmtpReset:Enabled"] = "false",
            ["EmailNotifications:Enabled"] = "false",
            ["RewardsEngine:ExpiryWorkerEnabled"] = "false",
            ["RazorpayCheckout:Enabled"] = "false",
            ["RazorpayCheckout:CouponsEnabled"] = "false",
            ["GstInvoices:Enabled"] = "false",
            ["RazorpayCheckout:ReconciliationEnabled"] = "false",
            ["OrderExpiry:Enabled"] = "false"
        }));
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IAuthService>();
            services.AddSingleton<IAuthService>(new TestAuthService());
        });
    }

    private sealed class TestAuthService : IAuthService
    {
        public Task<AuthResult> RegisterAsync(RegisterRequest request, string? ip, CancellationToken ct) => Task.FromResult(new AuthResult(AuthStatus.Conflict));
        public Task<AuthResult> LoginAsync(LoginRequest request, string? ip, CancellationToken ct) => Task.FromResult(new AuthResult(AuthStatus.InvalidCredentials));
        public Task<AuthResult> RefreshAsync(RefreshTokenRequest request, string? ip, CancellationToken ct) => Task.FromResult(new AuthResult(AuthStatus.InvalidToken));
        public Task<AuthResult> ForgotAsync(ForgotPasswordRequest request, CancellationToken ct) => Task.FromResult(new AuthResult(AuthStatus.Unavailable));
        public Task<AuthResult> ResetAsync(ResetPasswordRequest request, CancellationToken ct) => Task.FromResult(new AuthResult(AuthStatus.InvalidToken));
        public Task LogoutAsync(Guid userId, Guid sessionId, string? ip, CancellationToken ct) => Task.CompletedTask;
        public Task LogoutAllAsync(Guid userId, string? ip, CancellationToken ct) => Task.CompletedTask;
        public Task RevokeUserSessionsAsync(Guid actorId, Guid targetUserId, string? ip, CancellationToken ct) => Task.CompletedTask;
        public Task<UserProfileDto?> GetProfileAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult<UserProfileDto?>(new(userId, "Test", "User", "test@example.invalid", null, UserRole.Customer, false, false));
        public Task<UserProfileDto?> UpdateStaffProfileAsync(Guid userId,UpdateProfileRequest input,CancellationToken ct)=>
            Task.FromResult<UserProfileDto?>(new(userId,input.FirstName,input.LastName,"test@example.invalid",input.Mobile,UserRole.Admin,false,false));
        public Task<bool> ValidateSessionAsync(Guid userId, Guid sessionId, string role, bool emailVerified, CancellationToken ct) =>
            Task.FromResult(userId == UserId && sessionId == SessionId);
    }
}
