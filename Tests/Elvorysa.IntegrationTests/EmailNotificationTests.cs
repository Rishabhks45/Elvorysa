using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.Application.Auth;
using Elvorysa.Application.Settings;
using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Role=Elvorysa.Domain.Identity.UserRole;

namespace Elvorysa.IntegrationTests;
public sealed class EmailNotificationTests(AuthTestFactory factory):IClassFixture<AuthTestFactory>
{
    private HttpClient Client(Role role)
    {
        var client=factory.CreateClient();var now=DateTimeOffset.UtcNow;
        var token=factory.Services.GetRequiredService<IAuthTokenIssuer>().Issue(new User{Id=AuthTestFactory.UserId,Role=role},AuthTestFactory.SessionId,now,now.AddDays(7)).Token;
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
        return client;
    }
    [Fact]
    public async Task AnonymousCannotAccessLogsOrPreferences()
    {
        using var client=factory.CreateClient();
        using var logs=await client.GetAsync("/api/v1/admin/email-notifications/logs");
        using var preference=await client.GetAsync("/api/v1/customer/cart-reminders");
        Assert.Equal(HttpStatusCode.Unauthorized,logs.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,preference.StatusCode);
    }
    [Theory]
    [InlineData(Role.Customer)]
    [InlineData(Role.BackofficeUser)]
    public async Task NonAdminsCannotReadEmailLogs(Role role)
    {
        using var client=Client(role);
        using var response=await client.GetAsync("/api/v1/admin/email-notifications/logs");
        Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
    }
    [Theory]
    [InlineData(Role.Admin)]
    [InlineData(Role.BackofficeUser)]
    public async Task StaffCannotChangeCustomerConsent(Role role)
    {
        using var client=Client(role);
        using var response=await client.PutAsJsonAsync("/api/v1/customer/cart-reminders",new CartReminderPreference(true));
        Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
    }
    [Fact]
    public void AllBuiltInTemplatesUseOnlyDeclaredVariables()
    {
        foreach(var (code,definition) in EmailTemplates.Definitions)
        {
            Assert.True(EmailTemplates.Supported(code,definition.Subject,definition.Body));
            var values=definition.Variables.ToDictionary(x=>x,x=>"sample");
            Assert.DoesNotContain("{{",EmailTemplates.Render(definition.Subject,values));
            Assert.DoesNotContain("{{",EmailTemplates.Render(definition.Body,values));
        }
    }
    [Fact]
    public void RejectUnknownEventOrVariable()
    {
        Assert.False(EmailTemplates.Supported("PASSWORD_RESET","Reset","{{Token}}"));
        Assert.False(EmailTemplates.Supported("WELCOME","Welcome","{{Password}}"));
        Assert.Throws<InvalidOperationException>(()=>EmailTemplates.Render("Hi {{FirstName}}",new Dictionary<string,string>()));
    }
    [Fact]
    public void SubstitutionIsNotRecursive()
    {
        var values=new Dictionary<string,string>{{"FirstName","{{Amount}}"},{"Amount","100"}};
        Assert.Equal("Hello {{Amount}}",EmailTemplates.Render("Hello {{FirstName}}",values));
    }
    [Fact]
    public void DeliveryDefaultsToDisabled()
    {
        var options=new EmailNotificationOptions();
        Assert.False(options.Enabled);
        Assert.False(options.RecoveryEnabled);
        Assert.False(options.Configured);
    }
}
