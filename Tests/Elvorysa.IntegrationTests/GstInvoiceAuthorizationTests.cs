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
public sealed class GstInvoiceAuthorizationTests(AuthTestFactory factory):IClassFixture<AuthTestFactory>
{
    private HttpClient Client(Role role)
    {
        var client=factory.CreateClient();var now=DateTimeOffset.UtcNow;
        var token=factory.Services.GetRequiredService<IAuthTokenIssuer>()
            .Issue(new User{Id=AuthTestFactory.UserId,Role=role},AuthTestFactory.SessionId,now,now.AddDays(7)).Token;
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
        return client;
    }
    [Fact]
    public async Task AnonymousCannotDownload()
    {
        using var client=factory.CreateClient();
        foreach(var path in new[]{"admin","customer"})
        {
            using var response=await client.GetAsync("/api/v1/"+path+"/gst-invoices/"+Guid.NewGuid()+"/pdf");
            Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
        }
    }
    [Theory]
    [InlineData(Role.Customer)]
    [InlineData(Role.BackofficeUser)]
    public async Task NonAdminCannotIssueOrDownloadAsAdmin(Role role)
    {
        using var client=Client(role);
        using var issue=await client.PostAsJsonAsync("/api/v1/admin/gst-invoices/issue",new IssueGstInvoiceRequest(Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.Forbidden,issue.StatusCode);
        using var pdf=await client.GetAsync("/api/v1/admin/gst-invoices/"+Guid.NewGuid()+"/pdf");
        Assert.Equal(HttpStatusCode.Forbidden,pdf.StatusCode);
    }
    [Fact]
    public async Task DisabledIssuanceFailsBeforeDatabaseAccess()
    {
        using var client=Client(Role.Admin);
        using var issue=await client.PostAsJsonAsync("/api/v1/admin/gst-invoices/issue",new IssueGstInvoiceRequest(Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.ServiceUnavailable,issue.StatusCode);
    }
}
