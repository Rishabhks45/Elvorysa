using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Role=Elvorysa.Domain.Identity.UserRole;

namespace Elvorysa.IntegrationTests;
public sealed class RewardsAuthorizationTests(AuthTestFactory factory):IClassFixture<AuthTestFactory>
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
    [InlineData("customer/rewards")]
    [InlineData("customer/rewards/history")]
    [InlineData("admin/rewards/loyalty")]
    [InlineData("admin/rewards/gift-cards")]
    public async Task AnonymousCannotReadRewards(string path)
    {
        using var client=factory.CreateClient();
        using var response=await client.GetAsync("/api/v1/"+path);
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
    }
    [Theory]
    [InlineData(Role.Customer)]
    [InlineData(Role.BackofficeUser)]
    public async Task NonAdminCannotAdjustOrReadAdminRewards(Role role)
    {
        using var client=Client(role);
        foreach(var path in new[]{"loyalty","gift-cards","gift-cards/"+Guid.NewGuid()+"/history"})
        {
            using var response=await client.GetAsync("/api/v1/admin/rewards/"+path);
            Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
        }
        using var adjust=await client.PostAsJsonAsync("/api/v1/admin/rewards/loyalty/adjust",new LoyaltyAdjustmentRequest(Guid.NewGuid(),Guid.NewGuid(),100,"Correction"));
        Assert.Equal(HttpStatusCode.Forbidden,adjust.StatusCode);
    }
    [Theory]
    [InlineData(Role.Admin)]
    [InlineData(Role.BackofficeUser)]
    public async Task StaffCannotAccessCustomerRewards(Role role)
    {
        using var client=Client(role);
        using var response=await client.GetAsync("/api/v1/customer/rewards");
        Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
    }
    [Fact]
    public async Task InvalidAdjustmentRejectedBeforePersistence()
    {
        using var client=Client(Role.Admin);
        using var response=await client.PostAsJsonAsync("/api/v1/admin/rewards/loyalty/adjust",new LoyaltyAdjustmentRequest(Guid.NewGuid(),Guid.NewGuid(),0,"Correction"));
        Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
    }
    [Fact]
    public async Task InvalidCustomerPaginationRejected()
    {
        using var client=Client(Role.Customer);
        using var response=await client.GetAsync("/api/v1/customer/rewards/history?page=0");
        Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
    }
    [Theory]
    [InlineData(Role.Customer)]
    [InlineData(Role.BackofficeUser)]
    public async Task NonAdminCannotCreditWalletOrIssueGiftCard(Role role)
    {
        using var client=Client(role);
        using var wallet=await client.PostAsJsonAsync("/api/v1/admin/rewards/wallet/adjust",new WalletAdjustmentRequest(Guid.NewGuid(),Guid.NewGuid(),100m,"Test"));
        using var card=await client.PostAsJsonAsync("/api/v1/admin/rewards/gift-cards/issue",new IssueGiftCardRequest(Guid.NewGuid(),Guid.NewGuid(),100m,DateTimeOffset.UtcNow.AddMonths(1),"Test"));
        Assert.Equal(HttpStatusCode.Forbidden,wallet.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,card.StatusCode);
    }
    [Fact]
    public async Task InvalidWalletOrGiftAmountRejected()
    {
        using var client=Client(Role.Admin);
        using var wallet=await client.PostAsJsonAsync("/api/v1/admin/rewards/wallet/adjust",new WalletAdjustmentRequest(Guid.NewGuid(),Guid.NewGuid(),0m,"Test"));
        using var card=await client.PostAsJsonAsync("/api/v1/admin/rewards/gift-cards/issue",new IssueGiftCardRequest(Guid.NewGuid(),Guid.NewGuid(),-1m,DateTimeOffset.UtcNow.AddMonths(1),"Test"));
        Assert.Equal(HttpStatusCode.BadRequest,wallet.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,card.StatusCode);
    }
}
