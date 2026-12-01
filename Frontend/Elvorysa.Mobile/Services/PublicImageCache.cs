using System.Security.Cryptography;
using System.Text;

namespace Elvorysa.Mobile.Services;

// Public API-owned raster media only. Never use this transport for avatars,
// external hosts, authenticated endpoints or SVG. No credentials are sent.
public sealed class PublicImageCache(HttpClient http, Uri origin, string root, Func<bool> online, TimeProvider clock)
{
    private const int MaxBytes = 512 * 1024;
    private const long TotalBytes = 32L * 1024 * 1024;
    private const int MaxEntries = 100;
    private readonly SemaphoreSlim disk = new(1,1);
    private readonly SemaphoreSlim network = new(3,3);
    private static readonly TimeSpan Fresh = TimeSpan.FromHours(12), OfflineAge = TimeSpan.FromDays(7);

    public bool Allowed(string? value) => TryGetAllowedMediaType(value, origin) is not null;

    internal static string? TryGetAllowedMediaType(string? value, Uri origin)
    {
        if(!Uri.TryCreate(value,UriKind.Absolute,out var uri)||(uri.Scheme!="https"&&!(origin.Scheme=="http"&&origin.Host=="10.0.2.2"&&origin.Port==5081&&uri.Scheme=="http"))||
            uri.Scheme!=origin.Scheme||
            !string.Equals(uri.IdnHost,origin.IdnHost,StringComparison.OrdinalIgnoreCase)||
            uri.Port!=origin.Port||uri.UserInfo.Length!=0||uri.Query.Length!=0||uri.Fragment.Length!=0)return null;
        var path=uri.AbsolutePath;
        if(!path.StartsWith("/uploads/products/",StringComparison.Ordinal)&&
           !path.StartsWith("/uploads/cms/",StringComparison.Ordinal))return null;
        if(path.Contains('%')||path.Contains("..",StringComparison.Ordinal)||path.Contains('\\'))return null;
        return Mime(Path.GetExtension(path));
    }

    internal static bool ValidRaster(string mime, byte[] bytes) => Raster(mime, bytes);

    private static string? Mime(string extension)=>extension.ToLowerInvariant() switch
    { ".png"=>"image/png",".jpg" or ".jpeg"=>"image/jpeg",".webp"=>"image/webp",_=>null };

    private static bool Raster(string mime,byte[] b)=>mime switch
    {
        "image/png"=>b.Length>=24&&b.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}),
        "image/jpeg"=>b.Length>=4&&b[0]==255&&b[1]==216&&b[2]==255,
        "image/webp"=>b.Length>=16&&b.AsSpan(0,4).SequenceEqual("RIFF"u8)&&b.AsSpan(8,4).SequenceEqual("WEBP"u8),
        _=>false
    };
    private static string Data(string mime,byte[] bytes)=>"data:"+mime+";base64,"+Convert.ToBase64String(bytes);

    // Null means no bounded cached copy. The caller may use normal browser loading
    // while online (e.g. large hero images) or render its missing-image state offline.
    public Task<string?> ResolveAsync(string value,CancellationToken ct=default)
    {
        if(!Allowed(value))return Task.FromResult<string?>(null);
        var uri=new Uri(value);var mime=Mime(Path.GetExtension(uri.AbsolutePath))!;
        var key=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(uri.AbsoluteUri)));
        var path=Path.Combine(root,key+".img");
        var connected=online();
        return Task.Run(async ()=>{
            var found=await Read(path,mime,connected?Fresh:OfflineAge,ct).ConfigureAwait(false);
            if(found is not null||!connected)return found;
            await network.WaitAsync(ct).ConfigureAwait(false);
            try
            {
                found=await Read(path,mime,Fresh,ct).ConfigureAwait(false);
                if(found is not null)return found;
                using var request=new HttpRequestMessage(HttpMethod.Get,uri);
                using var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct).ConfigureAwait(false);
                if(!response.IsSuccessStatusCode||response.Content.Headers.ContentLength>MaxBytes||
                    response.Content.Headers.ContentType?.MediaType!=mime||
                    response.Headers.CacheControl is {NoStore:true} or {Private:true})return null;
                await using var stream=await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                using var memory=new MemoryStream();var buffer=new byte[8192];int read;
                while((read=await stream.ReadAsync(buffer,ct).ConfigureAwait(false))>0)
                {
                    if(memory.Length+read>MaxBytes)return null;
                    memory.Write(buffer,0,read);
                }
                var bytes=memory.ToArray();
                if(!Raster(mime,bytes))return null;
                await Write(path,bytes,ct).ConfigureAwait(false);
                return Data(mime,bytes);
            }
            catch(HttpRequestException){return null;}
            catch(IOException){return null;}
            catch(OperationCanceledException) when(!ct.IsCancellationRequested){return null;}
            finally{network.Release();}
        },ct);
    }
    private async Task<string?> Read(string path,string mime,TimeSpan age,CancellationToken ct)
    {
        await disk.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var file=new FileInfo(path);
            if(!file.Exists||file.Length>MaxBytes||clock.GetUtcNow().UtcDateTime-file.LastWriteTimeUtc>age)return null;
            var bytes=await File.ReadAllBytesAsync(path,ct).ConfigureAwait(false);
            return bytes.Length<=MaxBytes&&Raster(mime,bytes)?Data(mime,bytes):null;
        }
        catch(IOException){return null;}
        catch(UnauthorizedAccessException){return null;}
        finally{disk.Release();}
    }
    private async Task Write(string path,byte[] bytes,CancellationToken ct)
    {
        await disk.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(root);
            var temp=path+".tmp";
            try
            {
                await File.WriteAllBytesAsync(temp,bytes,ct).ConfigureAwait(false);
                File.Move(temp,path,true);File.SetLastWriteTimeUtc(path,clock.GetUtcNow().UtcDateTime);
            }
            finally{if(File.Exists(temp))File.Delete(temp);}
            long used=0;int count=0;
            foreach(var f in new DirectoryInfo(root).EnumerateFiles("*.img").OrderByDescending(x=>x.LastWriteTimeUtc))
            {
                if(clock.GetUtcNow().UtcDateTime-f.LastWriteTimeUtc>OfflineAge||count>=MaxEntries||used+f.Length>TotalBytes)
                {f.Delete();continue;}
                used+=f.Length;count++;
            }
        }
        catch(IOException){}
        catch(UnauthorizedAccessException){}
        finally{disk.Release();}
    }
}
