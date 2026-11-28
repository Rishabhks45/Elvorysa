using System.Net;
using System.Net.Http.Json;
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
    [InlineData("/api/v1/customer/returns")]
    public async Task AnonymousCannotAccessCommerceData(string path)
    {
        using var client=factory.CreateClient();
        using var response=await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
    }
    [Fact]public async Task AnonymousCannotModifyStockThroughFulfillment()
    {
        using var client=factory.CreateClient();
        using var response=await client.PutAsJsonAsync($"/api/v1/admin/fulfillment/orders/{Guid.NewGuid():D}/status",new FulfillmentTransitionRequest("Shipped","test","test"));
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
    }
}
