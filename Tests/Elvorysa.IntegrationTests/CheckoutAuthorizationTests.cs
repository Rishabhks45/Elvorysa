using System.Net;
using System.Net.Http.Json;
using Elvorysa.Contracts;
using Xunit;

namespace Elvorysa.IntegrationTests;
public sealed class CheckoutAuthorizationTests(AuthTestFactory factory):IClassFixture<AuthTestFactory>
{
    [Fact]public async Task AnonymousCannotCheckout()
    {
        using var client=factory.CreateClient();
        using var result=await client.GetAsync("/api/v1/checkout/availability");
        Assert.Equal(HttpStatusCode.Unauthorized,result.StatusCode);
    }
    [Fact]public async Task AnonymousCannotSubmitRefund()
    {
        using var client=factory.CreateClient();
        using var result=await client.PostAsJsonAsync($"/api/v1/admin/refunds/razorpay/returns/{Guid.NewGuid():D}",new SubmitRefundRequest(100));
        Assert.Equal(HttpStatusCode.Unauthorized,result.StatusCode);
    }
    [Fact]public async Task AnonymousCannotCancelOrder()
    {
        using var client=factory.CreateClient();
        using var result=await client.PostAsJsonAsync($"/api/v1/checkout/orders/{Guid.NewGuid():D}/cancel",new {});
        Assert.Equal(HttpStatusCode.Unauthorized,result.StatusCode);
    }
}
