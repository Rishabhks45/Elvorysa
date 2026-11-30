using Elvorysa.Application.Settings;
using Elvorysa.Contracts;
using Elvorysa.Api.Auth;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace Elvorysa.Api.Controllers;
[Authorize(Policy=AuthPolicies.CustomerOnly)]
[EnableRateLimiting(RateLimitPolicies.Auth)]
[Route("api/v1/customer/push-devices")]
public sealed class PushDevicesController(ISender sender):ApiControllerBase
{
    [HttpPut]
    public async Task<ActionResult<ApiResponse<PushDevicePreference>>> Register(RegisterPushDeviceRequest input,CancellationToken ct)
        =>ApiOk(await sender.Send(new RegisterPushDeviceCommand(Actor,SessionId,input),ct));
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<PushDevicePreference>>> Remove(Guid id,CancellationToken ct)
        =>ApiOk(await sender.Send(new RemovePushDeviceCommand(Actor,SessionId,id),ct));
}
