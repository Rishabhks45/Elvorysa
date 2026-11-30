using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Elvorysa.Contracts;
using Elvorysa.WebServer.Models;

namespace Elvorysa.WebServer.Security;
public sealed class ServerPublicStoreReader(IHttpClientFactory clients):IPublicStoreReader
{
    public async Task<T> Get<T>(string path,CancellationToken ct=default)
    {
        var route=path.Split('?')[0];
        if(!Regex.IsMatch(route,@"^(?:store-settings|categories|brands|catalog-filters|offers|products(?:/[a-z0-9-]{1,220})?|cms/homepage|cms/collections(?:/[a-z0-9-]{1,180})?)$",RegexOptions.CultureInvariant))
            throw new UiApiException(403,"Public read not permitted.");
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));
        using var client=clients.CreateClient("BackendBff");
        using var response=await client.GetAsync("api/v1/"+path,timeout.Token);
        if(!response.IsSuccessStatusCode)throw new UiApiException((int)response.StatusCode,"Store data unavailable.");
        var envelope=await response.Content.ReadFromJsonAsync<ApiResponse<T>>(cancellationToken:timeout.Token);
        if(envelope is null||!envelope.Success||envelope.Data is null)throw new UiApiException(502,"Invalid store response.");
        return envelope.Data;
    }
}
