namespace Elvorysa.WebServer.Models;

// Only public storefront reads are allowed here. Authenticated requests still use UiApi.
public interface IPublicStoreReader
{
    Task<T> Get<T>(string path, CancellationToken ct = default);
}
