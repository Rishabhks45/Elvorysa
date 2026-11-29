using System.Net;
using System.Net.Http.Headers;
using Elvorysa.Application.Auth;
using Elvorysa.Application.Finance;
using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Role = Elvorysa.Domain.Identity.UserRole;

namespace Elvorysa.IntegrationTests;

public sealed class FinanceAuthorizationTests(AuthTestFactory factory):IClassFixture<AuthTestFactory>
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
    [InlineData("overview")]
    [InlineData("sales")]
    [InlineData("products")]
    [InlineData("customers")]
    [InlineData("invoices")]
    public async Task AnonymousCannotReadFinance(string path)
    {
        using var client=factory.CreateClient();using var response=await client.GetAsync("/api/v1/admin/finance/"+path);
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
    }
    [Theory]
    [InlineData(Role.Customer)]
    [InlineData(Role.BackofficeUser)]
    public async Task NonAdminCannotReadFinance(Role role)
    {
        using var client=Client(role);
        foreach(var path in new[]{"overview","sales","products","customers","invoices","invoices/preview/"+Guid.NewGuid()})
        {
            using var response=await client.GetAsync("/api/v1/admin/finance/"+path);
            Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
        }
    }
    [Theory]
    [InlineData("from=2026-12-31&to=2026-01-01")]
    [InlineData("from=2024-01-01&to=2026-01-01")]
    [InlineData("mode=999")]
    public async Task InvalidFinanceFiltersAreRejected(string query)
    {
        using var client=Client(Role.Admin);
        using var response=await client.GetAsync("/api/v1/admin/finance/overview?"+query);
        Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
    }
    [Fact]
    public void IndiaCalendarBoundaryConvertsToPreviousUtcDay()
    {
        Assert.Equal(new DateTimeOffset(2026,10,31,18,30,0,TimeSpan.Zero),FinanceDates.Start(new DateOnly(2026,11,1)));
        Assert.Equal(new DateOnly(2026,11,1),FinanceDates.IndiaDate(new DateTimeOffset(2026,10,31,18,30,0,TimeSpan.Zero)));
    }
}
