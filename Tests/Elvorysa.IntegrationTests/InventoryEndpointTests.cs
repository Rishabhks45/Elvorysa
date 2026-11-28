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

public sealed class InventoryEndpointTests(AuthTestFactory factory) : IClassFixture<AuthTestFactory>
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

    [Fact]
    public async Task AnonymousInventoryIsUnauthorized()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/v1/admin/inventory");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    [Fact]
    public async Task CustomerCannotReadInventory()
    {
        using var client = Client(Role.Customer);
        using var response = await client.GetAsync("/api/v1/admin/inventory");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
    [Theory]
    [InlineData(Role.BackofficeUser)]
    [InlineData(Role.Customer)]
    public async Task NonAdminCannotReadValuation(Role role)
    {
        using var client = Client(role);
        using var response = await client.GetAsync("/api/v1/admin/inventory/reports/valuation");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
    [Theory]
    [InlineData(Role.Admin)]
    [InlineData(Role.BackofficeUser)]
    public async Task StaffCanReachInputValidation(Role role)
    {
        using var client = Client(role);
        using var list = await client.GetAsync("/api/v1/admin/inventory?page=0");
        Assert.Equal(HttpStatusCode.BadRequest, list.StatusCode);
        using var adjustment = await client.PostAsJsonAsync($"/api/v1/admin/inventory/{Guid.NewGuid():D}/adjustments",
            new StockAdjustmentRequest(Guid.Empty, ManualStockOperation.StockOut, -5, ""));
        Assert.Equal(HttpStatusCode.BadRequest, adjustment.StatusCode);
        using var threshold = await client.PutAsJsonAsync($"/api/v1/admin/inventory/{Guid.NewGuid():D}/threshold", new StockThresholdRequest(-1));
        Assert.Equal(HttpStatusCode.BadRequest, threshold.StatusCode);
    }
}
