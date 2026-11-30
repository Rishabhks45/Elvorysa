using Elvorysa.Api.Auth;
using Elvorysa.Application.Auth;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
namespace Elvorysa.Api.Controllers;

[Route("api/v1/customer/email-verification")]
[Authorize(Policy=AuthPolicies.CustomerOnly)]
[EnableRateLimiting(RateLimitPolicies.PasswordReset)]
public sealed class EmailVerificationController(ISender sender):ApiControllerBase
{
    [HttpPost("send")]
    public async Task<ActionResult<ApiResponse<bool>>> Send(CancellationToken ct)=>ApiOk(await sender.Send(new SendEmailVerificationCommand(Actor),ct));
    [HttpPost("confirm")]
    public async Task<ActionResult<ApiResponse<bool>>> Confirm([FromBody] ConfirmEmailVerificationRequest input,CancellationToken ct)
        =>ApiOk(await sender.Send(new ConfirmEmailVerificationCommand(Actor,input.Code),ct));
}
