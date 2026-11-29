using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Role = Elvorysa.Domain.Identity.UserRole;

namespace Elvorysa.IntegrationTests;

public sealed class AuthEndpointTests(AuthTestFactory factory) : IClassFixture<AuthTestFactory>
{
    private string Issue(Role role, Guid? session = null, DateTimeOffset? issuedAt = null)
    {
        var issuer = factory.Services.GetRequiredService<IAuthTokenIssuer>();
        var now = issuedAt ?? DateTimeOffset.UtcNow;
        return issuer.Issue(new User { Id = AuthTestFactory.UserId, Role = role },
            session ?? AuthTestFactory.SessionId, now, now.AddDays(7)).Token;
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, string token)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request);
    }

    [Fact]
    public async Task AnonymousMeIsUnauthorized()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Role.Admin, HttpStatusCode.OK)]
    [InlineData(Role.BackofficeUser, HttpStatusCode.OK)]
    [InlineData(Role.Customer, HttpStatusCode.Forbidden)]
    public async Task StaffProfileRequiresStaffRole(Role role, HttpStatusCode expected)
    {
        using var response = await Send(HttpMethod.Get, "/api/v1/admin/auth/me", Issue(role));
        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData(Role.Admin, HttpStatusCode.NoContent)]
    [InlineData(Role.BackofficeUser, HttpStatusCode.Forbidden)]
    [InlineData(Role.Customer, HttpStatusCode.Forbidden)]
    public async Task OnlyAdminCanRevokeOtherUserSessions(Role role, HttpStatusCode expected)
    {
        using var response = await Send(HttpMethod.Post, $"/api/v1/admin/auth/users/{Guid.NewGuid():D}/revoke-sessions", Issue(role));
        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task InvalidSessionIsUnauthorized()
    {
        using var response = await Send(HttpMethod.Get, "/api/v1/auth/me", Issue(Role.Customer, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ExpiredTokenIsUnauthorized()
    {
        using var response = await Send(HttpMethod.Get, "/api/v1/auth/me", Issue(Role.Customer, issuedAt: DateTimeOffset.UtcNow.AddHours(-1)));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task InvalidSignatureIsUnauthorized()
    {
        var token = Issue(Role.Admin);
        var parts = token.Split('.');
        parts[2] = (parts[2][0] == 'A' ? "B" : "A") + parts[2][1..];
        using var response = await Send(HttpMethod.Get, "/api/v1/auth/me", string.Join(".", parts));
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task LoginValidationRejectsBadInput()
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("not-an-email", ""));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ForgotPasswordUnavailableWithoutDeliveryConfiguration()
    {
        using var client = factory.CreateClient();
        using var response = await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new ForgotPasswordRequest("test@example.invalid"));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public void PasswordHashRoundTrip()
    {
        var hasher = factory.Services.GetRequiredService<IPasswordService>();
        var user = new User();
        var password = "test-only-password-2026";
        user.PasswordHash = hasher.Hash(user, password);
        Assert.NotEqual(password, user.PasswordHash);
        Assert.True(hasher.Verify(user, password, out _));
        Assert.False(hasher.Verify(user, "another-test-password", out _));
    }

    [Fact]
    public async Task ProductionRequiresHttpsOrValidTrustedBffSecret()
    {
        var secret = "test-trusted-bff-secret-at-least-32-chars-2026";
        using var prodFactory = factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Production");
            b.UseSetting("TrustedBff:AllowHttp", "true");
            b.UseSetting("TrustedBff:Secret", secret);
            b.UseSetting("PaymentSecrets:EncryptionKey", Convert.ToBase64String(new byte[32]));
        });
        using var client = prodFactory.CreateClient();

        using var noHeader = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest("test@example.invalid", "AnyPassword123!"));
        Assert.Equal(HttpStatusCode.BadRequest, noHeader.StatusCode);

        using var badSecretReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest("test@example.invalid", "AnyPassword123!"))
        };
        badSecretReq.Headers.Add("X-Elvorysa-Forwarded-Proto", "https");
        badSecretReq.Headers.Add("X-Elvorysa-Bff-Secret", "wrong-secret-0000000000000000000000000");
        using var badSecretResp = await client.SendAsync(badSecretReq);
        Assert.Equal(HttpStatusCode.BadRequest, badSecretResp.StatusCode);

        using var trustedReq = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest("test@example.invalid", "AnyPassword123!"))
        };
        trustedReq.Headers.Add("X-Elvorysa-Forwarded-Proto", "https");
        trustedReq.Headers.Add("X-Elvorysa-Bff-Secret", secret);
        using var trustedResp = await client.SendAsync(trustedReq);
        Assert.Equal(HttpStatusCode.Unauthorized, trustedResp.StatusCode);
    }
}
