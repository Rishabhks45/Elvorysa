using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Elvorysa.ApiClient;
using Elvorysa.Contracts;
using Elvorysa.Mobile.Authentication;

namespace Elvorysa.Mobile.Services;
public sealed class PushRegistrationApi(HttpClient http,CustomerSession session)
{
    public Task<PushDevicePreference> Register(SessionIdentity owner,RegisterPushDeviceRequest input,CancellationToken ct)
        => Send(owner,HttpMethod.Put,"api/v1/customer/push-devices",input,ct);
    public Task<PushDevicePreference> Remove(SessionIdentity owner,Guid id,CancellationToken ct)
        => Send(owner,HttpMethod.Delete,$"api/v1/customer/push-devices/{id:D}",null,ct);
    private async Task<PushDevicePreference> Send(SessionIdentity owner,HttpMethod method,string path,object? input,CancellationToken ct)
    {
        using var request=new HttpRequestMessage(method,path);
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",await session.GetAccessTokenAsync(ct,owner));
        if(input is not null)request.Content=JsonContent.Create(input);
        using var response=await http.SendAsync(request,ct);
        if(response.StatusCode==HttpStatusCode.Unauthorized)await session.RejectAccessTokenAsync(owner,request.Headers.Authorization?.Parameter);
        var result=await response.ReadDataAsync<PushDevicePreference>(ct);
        if(!ReferenceEquals(owner,session.Identity))throw new UnauthorizedAccessException("Session changed.");
        return result;
    }
}
