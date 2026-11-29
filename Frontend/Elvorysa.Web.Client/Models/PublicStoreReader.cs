namespace GlowBeauty.Models;

// Only public storefront reads are allowed here. Authenticated requests still use UiApi.
public interface IPublicStoreReader
{
    Task<T> Get<T>(string path,CancellationToken ct=default);
}
public sealed class BrowserPublicStoreReader(UiApi api):IPublicStoreReader
{
    public Task<T> Get<T>(string path,CancellationToken ct=default)=>api.Get<T>(path);
}
