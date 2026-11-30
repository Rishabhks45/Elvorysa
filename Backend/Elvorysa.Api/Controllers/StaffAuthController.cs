using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Elvorysa.Application.Auth;
namespace Elvorysa.Api.Controllers;

[Route("api/v1/admin/auth")]
[Authorize(Policy = AuthPolicies.StaffOnly)]
public sealed class StaffAuthController(ISender sender) : ApiControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType<ApiResponse<UserProfileDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> Me(CancellationToken cancellationToken)
    {
        var profile = await sender.Send(new GetProfileQuery(Actor), cancellationToken);
        if (profile is null) return ApiError(401, "Invalid session.");
        return ApiOk(profile);
    }

    [HttpPut("me")]
    public async Task<ActionResult<ApiResponse<UserProfileDto>>> UpdateMe([FromBody]UpdateProfileRequest input,CancellationToken ct)
    {
        var profile=await sender.Send(new UpdateStaffProfileCommand(Actor,input),ct);
        if(profile is null)return ApiError(401,"Invalid staff session.");
        return ApiOk(profile);
    }

    [HttpPost("users/{userId:guid}/revoke-sessions")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [ProducesResponseType<object>(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RevokeSessions(Guid userId, CancellationToken cancellationToken)
    {
        await sender.Send(new RevokeUserSessionsCommand(Actor, userId, Ip), cancellationToken);
        return NoContent();
    }

}
