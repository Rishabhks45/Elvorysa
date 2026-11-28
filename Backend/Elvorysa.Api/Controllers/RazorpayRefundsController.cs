using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Elvorysa.Api.Auth;
namespace Elvorysa.Api.Controllers;
[Route("api/v1/admin/refunds/razorpay")]
[Authorize(Policy=AuthPolicies.AdminOnly)]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class RazorpayRefundsController(ISender sender):ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PageResult<RefundEligibleReturn>>>(200)]
    public async Task<ActionResult<ApiResponse<PageResult<RefundEligibleReturn>>>> List([FromQuery]int? page,CancellationToken ct)=>ApiOk(await sender.Send(new EligibleRefundsQuery(page??1),ct));
    [HttpPost("returns/{returnId:guid}")]
    [ProducesResponseType<ApiResponse<RazorpayRefundDto>>(200)]
    public async Task<ActionResult<ApiResponse<RazorpayRefundDto>>> Create(Guid returnId,[FromBody]SubmitRefundRequest request,CancellationToken ct)=>ApiOk(await sender.Send(new CreateRefundCommand(returnId,Actor,request.ExpectedAmount),ct));
    [HttpPost("{refundId:guid}/recover")]
    [ProducesResponseType<ApiResponse<RazorpayRefundDto>>(200)]
    public async Task<ActionResult<ApiResponse<RazorpayRefundDto>>> Recover(Guid refundId,[FromBody]RefundRecoveryRequest request,CancellationToken ct)=>ApiOk(await sender.Send(new RecoverRefundCommand(refundId,request.GatewayRefundId),ct));
}
