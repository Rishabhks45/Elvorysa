using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using Elvorysa.Domain.Identity;
using Elvorysa.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit;
using Role=Elvorysa.Domain.Identity.UserRole;

namespace Elvorysa.IntegrationTests;

[Collection("PostgreSQL integration")]
public sealed class AdminCatalogCmsWorkflowTests
{
    [Fact]
    public async Task AdminCreatesListsAndEditsCatalog()
    {
        await Run(async (client, _) =>
        {
            const string root="/api/v1/admin/catalog";
            var key=Guid.NewGuid().ToString("N");
            var brand=new BrandInput("QA Brand "+key,"qa-brand-"+key);
            var saved=await Write<CatalogSaved>(client,HttpMethod.Post,root+"/brands",brand);
            await Write<CatalogSaved>(client,HttpMethod.Put,root+"/brands/"+saved.Id,brand with { Name=brand.Name+" Updated" });
            Assert.Contains(await Get<BrandAdminDto[]>(client,root+"/brands"), b=>b.Id==saved.Id&&b.Data.Name==brand.Name+" Updated");
            var parent=await Write<CatalogSaved>(client,HttpMethod.Post,root+"/categories",new CategoryInput("QA Parent "+key,"qa-parent-"+key));
            var input=new CategoryInput("QA Child "+key,"qa-child-"+key,parent.Id);
            var child=await Write<CatalogSaved>(client,HttpMethod.Post,root+"/categories",input);
            await Write<CatalogSaved>(client,HttpMethod.Put,root+"/categories/"+child.Id,input with { DisplayOrder=12 });
            Assert.Contains(await Get<CategoryAdminDto[]>(client,root+"/categories"),c=>c.Id==child.Id&&c.Data.ParentId==parent.Id&&c.Data.DisplayOrder==12);
        });
    }

    [Fact]
    public async Task AdminPublishesAndEditsHomepageContentAndArchivesIt()
    {
        await Run(async (client,guest) =>
        {
            const string root="/api/v1/admin/cms";
            var key=Guid.NewGuid().ToString("N");
            var media=await Write<CmsMediaDto>(client,HttpMethod.Post,root+"/media",
                new CmsMediaUpload { Name="QA media "+key, Content=CmsImageValidationTests.BuildPng(false) });
            Assert.Equal(media.Id,Assert.Single((await Get<PageResult<CmsMediaDto>>(client,root+"/media?q="+key)).Items).Id);
            using(var image=await guest.GetAsync(media.Url)) Assert.Equal(HttpStatusCode.OK,image.StatusCode);
            var bannerInput=new CmsBannerInput { Title="QA Banner "+key, DesktopImageUrl=media.Url, RedirectUrl="/shop" };
            var banner=await Write<CmsBannerDto>(client,HttpMethod.Post,root+"/banners",bannerInput);
            var collectionInput=new CmsCollectionInput { Name="QA Collection "+key, Slug="qa-"+key, ImageUrl=media.Url };
            var collection=await Write<CmsCollectionDto>(client,HttpMethod.Post,root+"/collections",collectionInput);
            var sectionInput=new CmsSectionInput { Title="QA Homepage "+key,Type="hero",ItemIds=[banner.Id] };
            var section=await Write<CmsSectionDto>(client,HttpMethod.Post,root+"/sections",sectionInput);
            var homepage=await Get<CmsHomepage>(guest,"/api/v1/cms/homepage");
            Assert.Equal(banner.Id,Assert.Single(Assert.Single(homepage.Sections,s=>s.Title==section.Title).Banners).Id);
            sectionInput.Title += " Updated";
            await Write<CmsSectionDto>(client,HttpMethod.Put,root+"/sections/"+section.Id,sectionInput);
            Assert.Equal(new[]{banner.Id},Assert.Single((await Get<PageResult<CmsSectionDto>>(client,root+"/sections?q="+key)).Items).ItemIds);
            bannerInput.Title += " Updated";
            await Write<CmsBannerDto>(client,HttpMethod.Put,root+"/banners/"+banner.Id,bannerInput);
            Assert.Equal(bannerInput.Title,Assert.Single((await Get<PageResult<CmsBannerDto>>(client,root+"/banners?q="+key)).Items).Title);
            Assert.Equal(collection.Id,Assert.Single((await Get<PageResult<CmsCollectionDto>>(client,root+"/collections?q="+key)).Items).Id);
            Assert.Equal(collection.Name,(await Get<CmsPublicCollection>(guest,"/api/v1/cms/collections/"+collection.Slug)).Name);
            using(var blocked=await client.DeleteAsync(root+"/media/"+media.Id)) Assert.Equal(HttpStatusCode.Conflict,blocked.StatusCode);
            foreach(var path in new[]{"sections/"+section.Id,"banners/"+banner.Id,"collections/"+collection.Id,"media/"+media.Id})
            {
                using var archived=await client.DeleteAsync(root+"/"+path);
                Assert.Equal(HttpStatusCode.NoContent,archived.StatusCode);
            }
            Assert.DoesNotContain((await Get<CmsHomepage>(guest,"/api/v1/cms/homepage")).Sections,s=>s.Title==sectionInput.Title);
        });
    }

    private static async Task Run(Func<HttpClient,HttpClient,Task> action)
    {
        var cs=Environment.GetEnvironmentVariable("ELVORYSA_TEST_DB_CONNECTION");
        if(string.IsNullOrWhiteSpace(cs)) return;
        var settings=new NpgsqlConnectionStringBuilder(cs);
        Assert.Equal("elvorysa_ci_test",settings.Database);
        Assert.Contains(settings.Host,new[]{"127.0.0.1","localhost"});
        await using var factory=new AuthTestFactory();
        await using var app=factory.WithWebHostBuilder(builder=>builder.ConfigureAppConfiguration((_,c)=>c.AddInMemoryCollection(
            new Dictionary<string,string?> { ["ConnectionStrings:DefaultConnection"]=cs })));
        using var guest=app.CreateClient();
        using var admin=app.CreateClient();
        await using var scope=app.Services.CreateAsyncScope();
        var db=scope.ServiceProvider.GetRequiredService<ElvorysaDbContext>();
        await db.Database.MigrateAsync();
        var actor=await db.Users.FindAsync(AuthTestFactory.UserId);
        if(actor is null)
        {
            actor=new User { Id=AuthTestFactory.UserId,FirstName="QA",LastName="Admin",Email="catalog-fixture@example.invalid",
                NormalizedEmail="CATALOG-FIXTURE@EXAMPLE.INVALID",Role=Role.Admin,PasswordHash="fixture",EmailVerified=true };
            db.Users.Add(actor);
            await db.SaveChangesAsync();
        }
        var now=DateTimeOffset.UtcNow;
        var token=app.Services.GetRequiredService<IAuthTokenIssuer>().Issue(actor,AuthTestFactory.SessionId,now,now.AddDays(1)).Token;
        admin.DefaultRequestHeaders.Authorization=new AuthenticationHeaderValue("Bearer",token);
        await action(admin,guest);
    }

    private static async Task<T> Read<T>(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode,$"{response.RequestMessage?.RequestUri} returned {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<ApiResponse<T>>())!.Data!;
    }
    private static async Task<T> Get<T>(HttpClient client,string url)
    {
        using var response=await client.GetAsync(url);
        return await Read<T>(response);
    }
    private static async Task<T> Write<T>(HttpClient client,HttpMethod method,string url,object value)
    {
        using var request=new HttpRequestMessage(method,url){Content=JsonContent.Create(value)};
        using var response=await client.SendAsync(request);
        return await Read<T>(response);
    }
}
