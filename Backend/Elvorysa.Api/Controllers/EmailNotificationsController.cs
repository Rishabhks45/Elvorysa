using Elvorysa.Application.Settings;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Elvorysa.Api.Auth;

namespace Elvorysa.Api.Controllers;
[Authorize(Policy=AuthPolicies.AdminOnly)]
[Route("api/v1/admin/email-notifications")]
public sealed class EmailNotificationsController(ISender sender):ApiControllerBase
{
    [HttpGet("defaults")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<EmailTemplatePreset>>>> Defaults(CancellationToken ct)
        =>ApiOk(await sender.Send(new EmailTemplatePresetsQuery(),ct));
    [HttpPost("preview")]
    public async Task<ActionResult<ApiResponse<RenderedEmailTemplate>>> Preview([FromBody]EmailTemplateTestInput input,CancellationToken ct)
        =>ApiOk(await sender.Send(new EmailTemplatePreviewQuery(input),ct));
    [HttpPost("test")]
    [EnableRateLimiting(RateLimitPolicies.TestEmail)]
    public async Task<ActionResult<ApiResponse<bool>>> Test([FromBody]EmailTemplateTestInput input,CancellationToken ct)
        =>ApiOk(await sender.Send(new SendTestEmailCommand(Actor,input),ct));
    [HttpGet("logs")]
    public async Task<ActionResult<ApiResponse<EmailDeliveryOverview>>> Logs(int page=1,CancellationToken ct=default)
        =>ApiOk(await sender.Send(new EmailDeliveryLogsQuery(page),ct));
}
[Authorize(Policy=AuthPolicies.CustomerOnly)]
[Route("api/v1/customer/cart-reminders")]
public sealed class CartRemindersController(ISender sender):ApiControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<CartReminderPreference>>> Get(CancellationToken ct)
        =>ApiOk(await sender.Send(new CartReminderPreferenceQuery(Actor),ct));
    [HttpPut]
    public async Task<ActionResult<ApiResponse<CartReminderPreference>>> Save([FromBody]CartReminderPreference input,CancellationToken ct)
        =>ApiOk(await sender.Send(new SaveCartReminderPreferenceCommand(Actor,input.Enabled),ct));
}
