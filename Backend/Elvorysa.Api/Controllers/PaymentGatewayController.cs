using Elvorysa.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediatR;
using Elvorysa.Application.Payments;
namespace Elvorysa.Api.Controllers;

[Route("api/v1/admin/payment-gateways/razorpay")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class PaymentGatewayController(ISender sender) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<IReadOnlyList<RazorpayConfigurationDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<RazorpayConfigurationDto>>>> GetAll(CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new ListRazorpayConfigurationsQuery(), cancellationToken));
    }

    [HttpPut("{mode}")]
    [ProducesResponseType<ApiResponse<RazorpayConfigurationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<RazorpayConfigurationDto>>> Save(PaymentGatewayMode mode, [FromBody] SaveRazorpayConfigurationRequest request, CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new SaveRazorpayConfigurationCommand(mode, request, Actor), cancellationToken), "Gateway configuration saved.");
    }

    [HttpPost("webhook-events/{eventId:guid}/retry")]
    public async Task<ActionResult<ApiResponse<bool>>> Retry(Guid eventId,CancellationToken ct)=>ApiOk(await sender.Send(new RetryRazorpayWebhookCommand(eventId,Actor),ct));

    [HttpGet("webhook-events")]
    [ProducesResponseType<ApiResponse<PageResult<RazorpayWebhookEventDto>>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PageResult<RazorpayWebhookEventDto>>>> WebhookEvents([FromQuery] PaymentGatewayMode? mode, [FromQuery] string? status, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken)
    {
        return ApiOk(await sender.Send(new RazorpayWebhookEventsQuery(new(mode, status, page ?? 1, pageSize ?? 50)), cancellationToken));
    }

}
