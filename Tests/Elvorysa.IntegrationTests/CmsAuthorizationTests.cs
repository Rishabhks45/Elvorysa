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

public sealed class CmsAuthorizationTests(AuthTestFactory factory) : IClassFixture<AuthTestFactory>
{
    private HttpClient Client(Role role)
    {
        var client=factory.CreateClient();
        var now=DateTimeOffset.UtcNow;
        var token=factory.Services.GetRequiredService<IAuthTokenIssuer>()
            .Issue(new User{Id=AuthTestFactory.UserId,Role=role},AuthTestFactory.SessionId,now,now.AddDays(7)).Token;
        client.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
        return client;
    }

    [Theory]
    [InlineData("media")]
    [InlineData("product-gallery")]
    [InlineData("banners")]
    [InlineData("collections")]
    [InlineData("sections")]
    [InlineData("options/products")]
    public async Task AnonymousCannotAccessCmsManagement(string path)
    {
        using var client=factory.CreateClient();
        using var response=await client.GetAsync("/api/v1/admin/cms/"+path);
        Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
    }

    [Theory]
    [InlineData(Role.Customer)]
    [InlineData(Role.BackofficeUser)]
    public async Task NonAdminCannotManageCms(Role role)
    {
        using var client=Client(role);
        foreach(var path in new[]{"media","product-gallery","banners","collections","sections","options/products"})
        {
            using var response=await client.GetAsync("/api/v1/admin/cms/"+path);
            Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
        }
        using var lookup=await client.PostAsJsonAsync("/api/v1/admin/cms/options/products",new CmsOptionLookup([Guid.NewGuid()]));
        Assert.Equal(HttpStatusCode.Forbidden,lookup.StatusCode);
        using var create=await client.PostAsJsonAsync("/api/v1/admin/cms/banners",new CmsBannerInput());
        Assert.Equal(HttpStatusCode.Forbidden,create.StatusCode);
        using var delete=await client.DeleteAsync("/api/v1/admin/cms/banners/"+Guid.NewGuid());
        Assert.Equal(HttpStatusCode.Forbidden,delete.StatusCode);
    }

    [Fact]
    public async Task AdminInvalidInputIsRejected()
    {
        using var client=Client(Role.Admin);
        foreach(var path in new[]{"media","product-gallery","banners","collections","sections","options/products"})
        {
            using var response=await client.GetAsync("/api/v1/admin/cms/"+path+"?page=0");
            Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
        }
        using var lookup=await client.PostAsJsonAsync("/api/v1/admin/cms/options/products",new CmsOptionLookup([Guid.Empty]));
        Assert.Equal(HttpStatusCode.BadRequest,lookup.StatusCode);
        using var media=await client.PostAsJsonAsync("/api/v1/admin/cms/media",new CmsMediaUpload());
        Assert.Equal(HttpStatusCode.BadRequest,media.StatusCode);
        using var banner=await client.PostAsJsonAsync("/api/v1/admin/cms/banners",new CmsBannerInput{Title="Campaign",DesktopImageUrl="/uploads/cms/image.png",RedirectUrl="//example.com"});
        Assert.Equal(HttpStatusCode.BadRequest,banner.StatusCode);
        using var collection=await client.PostAsJsonAsync("/api/v1/admin/cms/collections",new CmsCollectionInput{Name="Collection",Slug="bad slug"});
        Assert.Equal(HttpStatusCode.BadRequest,collection.StatusCode);
        using var section=await client.PostAsJsonAsync("/api/v1/admin/cms/sections",new CmsSectionInput{Title="Section",Type="invalid"});
        Assert.Equal(HttpStatusCode.BadRequest,section.StatusCode);
    }

    [Fact]
    public async Task PublicCollectionSearchReachesValidationWithoutAuthentication()
    {
        using var client=factory.CreateClient();
        using var response=await client.GetAsync("/api/v1/cms/collections?page=0");
        Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);
    }
}
