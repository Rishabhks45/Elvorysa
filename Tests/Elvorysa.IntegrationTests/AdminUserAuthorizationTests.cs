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

public sealed class AdminUserAuthorizationTests(AuthTestFactory factory) : IClassFixture<AuthTestFactory>
{
    private HttpClient Client(Role role)
    {
        var client = factory.CreateClient();
        var now = DateTimeOffset.UtcNow;
        var token = factory.Services.GetRequiredService<IAuthTokenIssuer>()
            .Issue(new User { Id = AuthTestFactory.UserId, Role = role }, AuthTestFactory.SessionId, now, now.AddDays(7)).Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    [Theory]
    [InlineData("customers")]
    [InlineData("backoffice-users")]
    [InlineData("activity-logs")]
    public async Task AnonymousCannotRead(string path)
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/v1/admin/" + path);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Role.Customer)]
    [InlineData(Role.BackofficeUser)]
    public async Task NonAdminCannotAccessUserManagement(Role role)
    {
        using var client = Client(role);
        foreach (var path in new[] { "customers", "backoffice-users", "activity-logs" })
        {
            using var response = await client.GetAsync("/api/v1/admin/" + path);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        using var create = await client.PostAsJsonAsync("/api/v1/admin/backoffice-users", new CreateBackofficeRequest());
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        foreach (var path in new[] { "customers", "backoffice-users" })
        {
            using var status = await client.PutAsJsonAsync($"/api/v1/admin/{path}/{Guid.NewGuid():D}/status", new SetManagedUserStatusRequest(false));
            Assert.Equal(HttpStatusCode.Forbidden, status.StatusCode);
        }
    }

    [Fact]
    public async Task AdminInvalidInputsAreRejectedBeforePersistence()
    {
        using var client = Client(Role.Admin);
        foreach (var path in new[] { "customers", "backoffice-users", "activity-logs" })
        {
            using var response = await client.GetAsync("/api/v1/admin/" + path + "?page=0");
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        using var create = await client.PostAsJsonAsync("/api/v1/admin/backoffice-users", new CreateBackofficeRequest());
        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        using var status = await client.PutAsJsonAsync($"/api/v1/admin/customers/{Guid.NewGuid():D}/status", new { });
        Assert.Equal(HttpStatusCode.BadRequest, status.StatusCode);
    }
}
