using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Elvorysa.Api.Auth;

namespace Elvorysa.Api.Controllers;
[Route("api/v1/checkout")]
[Authorize(Policy=AuthPolicies.CustomerOnly)]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class CheckoutController(ISender sender):ApiControllerBase
{
    [HttpGet("availability")]
    [ProducesResponseType<ApiResponse<CheckoutAvailability>>(200)]
    public async Task<ActionResult<ApiResponse<CheckoutAvailability>>> Availability(CancellationToken ct)=>ApiOk(await sender.Send(new CheckoutAvailabilityQuery(),ct));
    [HttpPost("quote")]
    [ProducesResponseType<ApiResponse<CheckoutQuote>>(200)]
    public async Task<ActionResult<ApiResponse<CheckoutQuote>>> Quote([FromBody]CheckoutQuoteRequest request,CancellationToken ct)=>ApiOk(await sender.Send(new CheckoutQuoteQuery(Actor,request),ct));
    [HttpPost("orders")]
    [ProducesResponseType<ApiResponse<CheckoutOrderDto>>(200)]
    public async Task<ActionResult<ApiResponse<CheckoutOrderDto>>> Place([FromBody]PlaceCheckoutOrderRequest request,CancellationToken ct)=>ApiOk(await sender.Send(new PlaceCheckoutOrderCommand(Actor,request),ct));
    [HttpPost("orders/{id:guid}/withdraw-cancellation")]
    public async Task<ActionResult<ApiResponse<bool>>> Withdraw(Guid id,CancellationToken ct)=>ApiOk(await sender.Send(new WithdrawCancellationCommand(id,Actor),ct));
    [HttpPost("orders/{id:guid}/cancel")]
    public async Task<ActionResult<ApiResponse<bool>>> Cancel(Guid id,CancellationToken ct)=>ApiOk(await sender.Send(new CancelCustomerOrderCommand(id,Actor),ct));
    [HttpGet("orders/{id:guid}")]
    [ProducesResponseType<ApiResponse<CheckoutOrderDto>>(200)]
    public async Task<ActionResult<ApiResponse<CheckoutOrderDto>>> Get(Guid id,CancellationToken ct)=>ApiOk(await sender.Send(new CheckoutOrderQuery(Actor,id),ct));
    [HttpGet("orders")]
    [ProducesResponseType<ApiResponse<PageResult<CheckoutOrderDto>>>(200)]
    public async Task<ActionResult<ApiResponse<PageResult<CheckoutOrderDto>>>> List([FromQuery]int? page,[FromQuery]string? group,CancellationToken ct)=>ApiOk(await sender.Send(new CheckoutOrdersQuery(Actor,page??1,group),ct));
}
