using System.Text;
using System.Xml;
using Elvorysa.Contracts;
using Elvorysa.WebServer.Models;
using Microsoft.AspNetCore.Mvc;

namespace Elvorysa.WebServer.Controllers;

public sealed class SeoController(IPublicStoreReader reader):ControllerBase
{
    private static string? Origin(SeoSettingsInput seo)
    {
        if(!Uri.TryCreate(seo.CanonicalOrigin,UriKind.Absolute,out var uri)||uri.Scheme!="https"||
            uri.HostNameType!=UriHostNameType.Dns||!uri.IsDefaultPort||uri.UserInfo!=""||
            uri.AbsolutePath!="/"||uri.Query!=""||uri.Fragment!="")return null;
        return uri.GetLeftPart(UriPartial.Authority);
    }
    [HttpGet("/robots.txt")]
    public async Task<IActionResult> Robots(CancellationToken ct)
    {
        Response.Headers.CacheControl="public,max-age=300";
        try
        {
            var seo=(await reader.Get<PublicStoreSettings>("store-settings",ct)).Seo;
            var origin=Origin(seo);
            if(origin is null)return Content("User-agent: *\nDisallow: /\n","text/plain");
            return Content("User-agent: *\nDisallow: /admin\nDisallow: /account\nDisallow: /checkout\nDisallow: /cart\nDisallow: /login\nDisallow: /register\nDisallow: /ui-api\nSitemap: "+origin+"/sitemap.xml\n","text/plain");
        }
        catch(Exception) when(!ct.IsCancellationRequested){Response.Headers.CacheControl="no-store";return StatusCode(503);}
    }
    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap(CancellationToken ct)
    {
        try
        {
            var store=await reader.Get<PublicStoreSettings>("store-settings",ct);
            var seo=store.Seo;
            var origin=Origin(seo);
            if(origin is null)return NotFound();
            var paths=new HashSet<string>(StringComparer.Ordinal){"/shop","/collections","/offers","/brands","/about","/help"};
            if(store.Policies is not null){paths.Add("/privacy");paths.Add("/terms");paths.Add("/return-policy");}
            foreach(var category in await reader.Get<CategoryDto[]>("categories",ct))
                if(!string.IsNullOrWhiteSpace(category.Slug))paths.Add("/category/"+Uri.EscapeDataString(category.Slug));
            for(int page=1;page<=100;page++)
            {
                var collections=await reader.Get<PageResult<CmsOption>>("cms/collections?page="+page+"&pageSize=100",ct);
                foreach(var collection in collections.Items)if(!string.IsNullOrWhiteSpace(collection.Slug))paths.Add("/collections/"+Uri.EscapeDataString(collection.Slug));
                if((long)page*collections.PageSize>=collections.TotalCount)break;
                if(collections.Items.Count==0||collections.PageSize<=0||page==100)return StatusCode(503);
            }
            if(!seo.NoIndex)paths.Add("/");
            const int maxPages=500;
            for(int page=1;page<=maxPages;page++)
            {
                var result=await reader.Get<PageResult<ProductDto>>("products?page="+page+"&pageSize=100",ct);
                if(result.TotalCount>49900)return StatusCode(503);
                foreach(var product in result.Items)
                    if(!string.IsNullOrWhiteSpace(product.Slug))paths.Add("/product/"+Uri.EscapeDataString(product.Slug));
                if((long)page*result.PageSize>=result.TotalCount)break;
                if(result.Items.Count==0||result.PageSize<=0||page==maxPages)return StatusCode(503);
            }
            if(paths.Count>50000)return StatusCode(503);
            using var stream=new MemoryStream();
            using(var xml=XmlWriter.Create(stream,new XmlWriterSettings{Encoding=new UTF8Encoding(false),Indent=true}))
            {
                xml.WriteStartDocument();xml.WriteStartElement("urlset","http://www.sitemaps.org/schemas/sitemap/0.9");
                foreach(var path in paths.OrderBy(p=>p,StringComparer.Ordinal))
                {xml.WriteStartElement("url");xml.WriteElementString("loc",origin+path);xml.WriteEndElement();}
                xml.WriteEndElement();xml.WriteEndDocument();
            }
            Response.Headers.CacheControl="public,max-age=300";
            return File(stream.ToArray(),"application/xml");
        }
        catch(Exception) when(!ct.IsCancellationRequested){Response.Headers.CacheControl="no-store";return StatusCode(503);}
    }
}
