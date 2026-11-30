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
public sealed class PushDeviceAuthorizationTests(AuthTestFactory factory):IClassFixture<AuthTestFactory>
{
    private const string Path="/api/v1/customer/push-devices";
    private static RegisterPushDeviceRequest Input()=>new(Guid.NewGuid(),"test-not-real-fcm-token","Android");
    private HttpClient Client(Role role)
    {
        var client=factory.CreateClient();var now=DateTimeOffset.UtcNow;
        var token=factory.Services.GetRequiredService<IAuthTokenIssuer>()
            .Issue(new User{Id=AuthTestFactory.UserId,Role=role},AuthTestFactory.SessionId,now,now.AddDays(7)).Token;
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
        return client;
    }
    [Fact]
    public async Task AnonymousCannotRegisterOrRemove()
    {
        using var client=factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.PutAsJsonAsync(Path,Input())).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await client.DeleteAsync(Path+"/"+Guid.NewGuid())).StatusCode);
    }
    [Theory]
    [InlineData(Role.Admin)]
    [InlineData(Role.BackofficeUser)]
    public async Task StaffCannotRegisterCustomerDevice(Role role)
    {
        using var client=Client(role);
        Assert.Equal(HttpStatusCode.Forbidden,(await client.PutAsJsonAsync(Path,Input())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,(await client.DeleteAsync(Path+"/"+Guid.NewGuid())).StatusCode);
    }
    [Fact]
    public async Task InvalidRegistrationRejectedBeforeDatabaseAccess()
    {
        using var client=Client(Role.Customer);
        Assert.Equal(HttpStatusCode.BadRequest,(await client.PutAsJsonAsync(Path,new RegisterPushDeviceRequest(Guid.Empty,"","Windows"))).StatusCode);
    }
}
