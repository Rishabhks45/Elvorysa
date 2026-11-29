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
public sealed class MarketingAuthorizationTests(AuthTestFactory factory):IClassFixture<AuthTestFactory>
{
    private HttpClient Client(Role role)
    {
        var client=factory.CreateClient();var now=DateTimeOffset.UtcNow;
        var token=factory.Services.GetRequiredService<IAuthTokenIssuer>()
            .Issue(new User{Id=AuthTestFactory.UserId,Role=role},AuthTestFactory.SessionId,now,now.AddDays(7)).Token;
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
        return client;
    }
    [Theory]
    [InlineData("coupons")]
    [InlineData("bundles")]
    [InlineData("variants")]
    [InlineData("reviews")]
    [InlineData("abandoned-carts")]
    public async Task AnonymousCannotAccessManagement(string path)
    {
        using var client=factory.CreateClient();using var response=await client.GetAsync("/api/v1/admin/marketing/"+path);
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
    }
    [Theory]
    [InlineData(Role.Customer)]
    [InlineData(Role.BackofficeUser)]
    public async Task NonAdminCannotManageMarketing(Role role)
    {
        using var client=Client(role);
        foreach(var path in new[]{"coupons","bundles","variants","reviews","abandoned-carts"})
        {
            using var response=await client.GetAsync("/api/v1/admin/marketing/"+path);
            Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
        }
        using var update=await client.PutAsJsonAsync("/api/v1/admin/marketing/reviews/"+Guid.NewGuid()+"/status",new ReviewStatusInput("Approved"));
        Assert.Equal(HttpStatusCode.Forbidden,update.StatusCode);
    }
    [Fact]
    public async Task CouponCannotBeActivatedWhenFeatureDisabled()
    {
        using var client=Client(Role.Admin);
        using var response=await client.PostAsJsonAsync("/api/v1/admin/marketing/coupons",new CouponInput{Code="TEST10",DiscountType="Percentage",DiscountValue=10,IsActive=true});
        Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
    }
    [Fact]
    public async Task InvalidBundleRejected()
    {
        using var client=Client(Role.Admin);
        using var response=await client.PostAsJsonAsync("/api/v1/admin/marketing/bundles",new BundleInput());
        Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
    }
    [Fact]
    public async Task ReviewRatingValidated()
    {
        using var client=Client(Role.Customer);
        using var response=await client.PostAsJsonAsync("/api/v1/reviews/"+Guid.NewGuid(),new ReviewInput(6,null,null));
        Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
    }
    [Fact]
    public async Task AnonymousCannotSubmitReview()
    {
        using var client=factory.CreateClient();
        using var response=await client.PostAsJsonAsync("/api/v1/reviews/"+Guid.NewGuid(),new ReviewInput(5,null,null));
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
    }
}
