using System.Net;
using System.Net.Http.Headers;
using Elvorysa.Mobile.Services;
using Xunit;
namespace Elvorysa.UnitTests;
public sealed class MobilePublicImageCacheTests:IDisposable
{
    private readonly string root=Path.Combine(Path.GetTempPath(),"elvorysa-images-"+Guid.NewGuid().ToString("N"));
    private readonly Clock clock=new();
    private bool online=true;
    private const string Url="https://api.example.invalid/uploads/products/test.png";
    private static readonly byte[] Png=Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+aHhoAAAAASUVORK5CYII=");
    private PublicImageCache Cache(Handler handler)=>new(new HttpClient(handler),new Uri("https://api.example.invalid"),root,()=>online,clock);
    [Fact]
    public async Task RepeatedReadAndOfflineRestartReuseBoundedCopy()
    {
        var handler=new Handler(Png,"image/png");var cache=Cache(handler);
        var data=await cache.ResolveAsync(Url);
        Assert.StartsWith("data:image/png;base64,",data);
        Assert.Equal(data,await cache.ResolveAsync(Url));
        online=false;
        Assert.Equal(data,await Cache(handler).ResolveAsync(Url));
        Assert.Equal(1,handler.Count);
        clock.Now=clock.Now.AddDays(8);
        Assert.Null(await Cache(handler).ResolveAsync(Url));
    }
    [Theory]
    [InlineData("https://other.example.invalid/uploads/products/test.png")]
    [InlineData("https://api.example.invalid/api/v1/customer/account/avatar")]
    [InlineData("https://api.example.invalid/uploads/products/test.svg")]
    [InlineData("https://api.example.invalid/uploads/products/test.png?secret=x")]
    public async Task UnsafeRoutesNeverFetched(string url)
    {
        var handler=new Handler(Png,"image/png");
        Assert.Null(await Cache(handler).ResolveAsync(url));Assert.Equal(0,handler.Count);
    }
    [Fact]
    public async Task RejectsOversizedAndMismatchedMedia()
    {
        Assert.Null(await Cache(new Handler(new byte[600*1024],"image/png")).ResolveAsync(Url));
        Assert.Null(await Cache(new Handler(Png,"text/html")).ResolveAsync(Url));
        Assert.Null(await Cache(new Handler(new byte[24],"image/png")).ResolveAsync(Url));
    }
    private sealed class Handler(byte[] bytes,string mime):HttpMessageHandler
    {
        public int Count;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct)
        {
            Count++;
            Assert.Null(request.Headers.Authorization);
            var content=new ByteArrayContent(bytes);content.Headers.ContentType=new MediaTypeHeaderValue(mime);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=content});
        }
    }
    private sealed class Clock:TimeProvider
    {
        public DateTimeOffset Now=new(2026,1,1,0,0,0,TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow()=>Now;
    }
    public void Dispose(){if(Directory.Exists(root))Directory.Delete(root,true);}
}
