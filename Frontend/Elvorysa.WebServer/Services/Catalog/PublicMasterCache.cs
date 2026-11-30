using Microsoft.Extensions.Caching.Memory;
namespace Elvorysa.WebServer.Services.Catalog;

// Cache only three explicitly public, bounded master-data routes.
// Never cache session, order, cart, payment or customer data.
public sealed class PublicMasterCache(IMemoryCache cache)
{
    private readonly Dictionary<string,SemaphoreSlim> gates = new(StringComparer.Ordinal)
    {
        ["categories"]=new(1,1),["brands"]=new(1,1),["store-settings"]=new(1,1)
    };
    private long generation;
    private static string Key(string path)=>"elvorysa.public-master:"+path;
    public bool Handles(string path)=>gates.ContainsKey(path);
    public async Task<T> GetAsync<T>(string path,Func<CancellationToken,Task<T>> load,CancellationToken ct)
    {
        if(!gates.TryGetValue(path,out var gate))return await load(ct);
        if(cache.TryGetValue(Key(path),out object? value)&&value is T result)return result;
        await gate.WaitAsync(ct);
        try
        {
            if(cache.TryGetValue(Key(path),out value)&&value is T cached)return cached;
            var version=Interlocked.Read(ref generation);
            var data=await load(ct);
            if(version==Interlocked.Read(ref generation))
                cache.Set(Key(path),data,TimeSpan.FromSeconds(15));
            return data;
        }
        finally{gate.Release();}
    }
    public void Invalidate()
    {
        Interlocked.Increment(ref generation);
        foreach(var path in gates.Keys)cache.Remove(Key(path));
    }
}
