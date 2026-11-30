using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using Elvorysa.Application.Auth;
using Elvorysa.Domain.Identity;
using Microsoft.Extensions.DependencyInjection;
using Role = Elvorysa.Domain.Identity.UserRole;
using Elvorysa.Contracts;
using Xunit;
namespace Elvorysa.IntegrationTests;
public sealed class CommerceAuthorizationTests(AuthTestFactory factory):IClassFixture<AuthTestFactory>
{
    [Theory]
    [InlineData("/api/v1/shopping/cart")]
    [InlineData("/api/v1/shopping/wishlist")]
    [InlineData("/api/v1/admin/store-configuration/tax-rates")]
    [InlineData("/api/v1/admin/store-configuration/shipping-methods")]
    [InlineData("/api/v1/admin/fulfillment/orders")]
    [InlineData("/api/v1/admin/fulfillment/returns")]
    [InlineData("/api/v1/admin/fulfillment/notifications")]
    [InlineData("/api/v1/admin/fulfillment/orders/00000000-0000-4000-8000-000000000101")]
    [InlineData("/api/v1/admin/fulfillment/returns/00000000-0000-4000-8000-000000000101")]
    [InlineData("/api/v1/customer/returns")]
    public async Task AnonymousCannotAccessCommerceData(string path)
    {
        using var client=factory.CreateClient();
        using var response=await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
    }
    [Theory]
    [InlineData("notifications")]
    [InlineData("orders/00000000-0000-4000-8000-000000000101")]
    [InlineData("returns/00000000-0000-4000-8000-000000000101")]
    public async Task CustomerCannotReadStaffCommerceDetails(string path)
    {
        using var client=factory.CreateClient();
        var now=DateTimeOffset.UtcNow;
        var token=factory.Services.GetRequiredService<IAuthTokenIssuer>()
            .Issue(new User{Id=AuthTestFactory.UserId,Role=Role.Customer},AuthTestFactory.SessionId,now,now.AddDays(7)).Token;
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
        using var response=await client.GetAsync("/api/v1/admin/fulfillment/"+path);
        Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
    }
    [Fact]public async Task AnonymousCannotModifyStockThroughFulfillment()
    {
        using var client=factory.CreateClient();
        using var response=await client.PutAsJsonAsync($"/api/v1/admin/fulfillment/orders/{Guid.NewGuid():D}/status",new FulfillmentTransitionRequest("Shipped","test","test"));
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
    }
}
