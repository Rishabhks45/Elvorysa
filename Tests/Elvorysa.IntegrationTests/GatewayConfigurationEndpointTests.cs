using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Role = Elvorysa.Domain.Identity.UserRole;

namespace Elvorysa.IntegrationTests;
public sealed class GatewayConfigurationEndpointTests(AuthTestFactory factory) : IClassFixture<AuthTestFactory>
{
    [Fact]
    public async Task AnonymousCannotListCredentials()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/v1/admin/payment-gateways/razorpay");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Role.BackofficeUser)]
    [InlineData(Role.Customer)]
    public async Task NonAdminCannotReadOrSaveCredentials(Role role)
    {
        using var client = factory.CreateClient();
        var now = DateTimeOffset.UtcNow;
        var token = factory.Services.GetRequiredService<IAuthTokenIssuer>()
            .Issue(new User { Id = AuthTestFactory.UserId, Role = role }, AuthTestFactory.SessionId, now, now.AddDays(7)).Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var read = await client.GetAsync("/api/v1/admin/payment-gateways/razorpay");
        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        using var write = await client.PutAsJsonAsync("/api/v1/admin/payment-gateways/razorpay/Test",
            new SaveRazorpayConfigurationRequest { KeyId = "rzp_test_placeholder", KeySecret = "test-only" });
        Assert.Equal(HttpStatusCode.Forbidden, write.StatusCode);
    }
}
