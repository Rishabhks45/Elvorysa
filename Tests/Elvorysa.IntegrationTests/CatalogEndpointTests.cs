using System.Net;
using System.Net.Http.Headers;
using Elvorysa.Application.Auth;
using Elvorysa.Domain.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
namespace Elvorysa.IntegrationTests;

public sealed class CatalogEndpointTests(AuthTestFactory factory) : IClassFixture<AuthTestFactory>
{
    [Fact]
    public async Task AnonymousCannotReadAdminCatalog()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/v1/admin/catalog/categories");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
    [Fact]
    public async Task CustomerCannotReadAdminCatalog()
    {
        using var client = factory.CreateClient();
        var issuer = factory.Services.GetRequiredService<IAuthTokenIssuer>();
        var now = DateTimeOffset.UtcNow;
        var token = issuer.Issue(new User { Id = AuthTestFactory.UserId, Role = UserRole.Customer }, AuthTestFactory.SessionId, now, now.AddDays(7)).Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.GetAsync("/api/v1/admin/catalog/categories");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.BackofficeUser)]
    public async Task StaffCanReachValidationBeforeDatabase(UserRole role)
    {
        using var client = factory.CreateClient();
        var issuer = factory.Services.GetRequiredService<IAuthTokenIssuer>();
        var now = DateTimeOffset.UtcNow;
        var token = issuer.Issue(new User { Id = AuthTestFactory.UserId, Role = role }, AuthTestFactory.SessionId, now, now.AddDays(7)).Token;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.GetAsync("/api/v1/admin/catalog/products?page=0");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
    [Fact]
    public async Task PublicInvalidSortReturnsBadRequest()
    {
        using var client=factory.CreateClient();
        using var response=await client.GetAsync("/api/v1/products?sort=unknown");
        Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
    }
    [Fact]
    public async Task PublicInvalidPriceRangeReturnsBadRequest()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/api/v1/products?minPrice=500&maxPrice=100");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
