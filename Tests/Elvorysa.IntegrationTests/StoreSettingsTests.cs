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

public sealed class StoreSettingsTests(AuthTestFactory factory):IClassFixture<AuthTestFactory>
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
    [InlineData("business")]
    [InlineData("seo")]
    [InlineData("templates")]
    public async Task AnonymousCannotReadAdminSettings(string path)
    {
        using var client=factory.CreateClient();
        using var response=await client.GetAsync("/api/v1/admin/store-settings/"+path);
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
    }
    [Theory]
    [InlineData(Role.Customer)]
    [InlineData(Role.BackofficeUser)]
    public async Task NonAdminCannotManageSettings(Role role)
    {
        using var client=Client(role);
        foreach(var path in new[]{"business","seo","templates"})
        {
            using var response=await client.GetAsync("/api/v1/admin/store-settings/"+path);
            Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
        }
        using var update=await client.PutAsJsonAsync("/api/v1/admin/store-settings/business",new BusinessSettingsInput());
        Assert.Equal(HttpStatusCode.Forbidden,update.StatusCode);
    }
    [Fact]
    public async Task InvalidInputsRejectedBeforePersistence()
    {
        using var client=Client(Role.Admin);
        using var business=await client.PutAsJsonAsync("/api/v1/admin/store-settings/business",new BusinessSettingsInput());
        Assert.Equal(HttpStatusCode.BadRequest,business.StatusCode);
        using var seo=await client.PutAsJsonAsync("/api/v1/admin/store-settings/seo",new SeoSettingsInput{CanonicalOrigin="https://example.invalid/path"});
        Assert.Equal(HttpStatusCode.BadRequest,seo.StatusCode);
        using var template=await client.PostAsJsonAsync("/api/v1/admin/store-settings/templates",new NotificationTemplateInput{Code="TEST",Channel="Email",Subject="Subject",Body="{{Invalid variable}}"});
        Assert.Equal(HttpStatusCode.BadRequest,template.StatusCode);
    }
    [Fact]
    public void GstinShapeChecksStateAndChecksum()
    {
        // Synthetic checksum fixture; not a verified registration.
        Assert.True(StoreSettingsRules.GstinShape("07ABCDE1234F1Z2","07"));
        Assert.False(StoreSettingsRules.GstinShape("07ABCDE1234F1Z3","07"));
        Assert.False(StoreSettingsRules.GstinShape("07ABCDE1234F1Z2","27"));
        Assert.True(StoreSettingsRules.GstinShape(null,"07"));
    }
    [Fact]
    public void TemplateVariablesAreExtractedWithoutExecutingCode()
    {
        Assert.Equal(new[]{"FirstName","OrderNumber"},StoreSettingsRules.Variables("Hi {{FirstName}} — {{OrderNumber}} {{FirstName}}"));
        Assert.False(StoreSettingsRules.ValidTemplate("{{x+y}}"));
    }
}
