using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Elvorysa.Api.Auth;

namespace Elvorysa.Api.Controllers;

[Route("api/v1/orders/{orderId:guid}/payments/razorpay")]
[Authorize(Policy=AuthPolicies.CustomerOnly)]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class RazorpayPaymentsController(ISender sender):ApiControllerBase
{
    [HttpPost("create-order")]
    [ProducesResponseType<ApiResponse<RazorpayCheckoutSession>>(200)]
    public async Task<ActionResult<ApiResponse<RazorpayCheckoutSession>>> CreateOrder(Guid orderId,CancellationToken ct)
        => ApiOk(await sender.Send(new CreateRazorpayOrderCommand(orderId,Actor),ct));
    [HttpPost("verify")]
    [ProducesResponseType<ApiResponse<RazorpayPaymentStatus>>(200)]
    public async Task<ActionResult<ApiResponse<RazorpayPaymentStatus>>> Verify(Guid orderId,[FromBody]VerifyRazorpayPaymentRequest request,CancellationToken ct)
        => ApiOk(await sender.Send(new VerifyRazorpayPaymentCommand(orderId,Actor,request),ct));
    [HttpGet]
    [ProducesResponseType<ApiResponse<RazorpayPaymentStatus>>(200)]
    public async Task<ActionResult<ApiResponse<RazorpayPaymentStatus>>> Status(Guid orderId,CancellationToken ct)
        => ApiOk(await sender.Send(new RazorpayPaymentStatusQuery(orderId,Actor),ct));
}

[Route("api/v1/admin/payments/razorpay")]
[Authorize(Policy=AuthPolicies.AdminOnly)]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class RazorpayPaymentAdminController(ISender sender):ApiControllerBase
{
    public sealed record RecoverRequest(string GatewayOrderId);
    [HttpGet]
    [ProducesResponseType<ApiResponse<PageResult<RazorpayPaymentSummary>>>(200)]
    public async Task<ActionResult<ApiResponse<PageResult<RazorpayPaymentSummary>>>> List([FromQuery]int? page,[FromQuery]int? pageSize,CancellationToken ct)
        => ApiOk(await sender.Send(new ListRazorpayPaymentsQuery(new(page??1,pageSize??24)),ct));
    [HttpPost("{paymentId:guid}/review-order")]
    public async Task<ActionResult<ApiResponse<RazorpayOrderReview>>> Review(Guid paymentId,CancellationToken ct)=>ApiOk(await sender.Send(new ReviewRazorpayOrderCommand(paymentId),ct));
    [HttpPost("{paymentId:guid}/reconcile")]
    [ProducesResponseType<ApiResponse<RazorpayPaymentStatus>>(200)]
    public async Task<ActionResult<ApiResponse<RazorpayPaymentStatus>>> Reconcile(Guid paymentId,[FromBody]ReconcileRazorpayPaymentRequest request,CancellationToken ct)
        => ApiOk(await sender.Send(new ReconcileRazorpayPaymentCommand(paymentId,request.GatewayPaymentId),ct));
    [HttpPost("{paymentId:guid}/recover-order")]
    [ProducesResponseType<ApiResponse<RazorpayCheckoutSession>>(200)]
    public async Task<ActionResult<ApiResponse<RazorpayCheckoutSession>>> Recover(Guid paymentId,[FromBody]RecoverRequest request,CancellationToken ct)
        => ApiOk(await sender.Send(new RecoverRazorpayOrderCommand(paymentId,request.GatewayOrderId),ct));
}
