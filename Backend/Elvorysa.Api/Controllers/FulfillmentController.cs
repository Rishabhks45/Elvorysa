using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Elvorysa.Api.Controllers;

[Route("api/v1/admin/fulfillment")]
[Authorize(Policy=AuthPolicies.StaffOnly)]
public sealed class FulfillmentController(ISender sender):ApiControllerBase
{
    [HttpGet("notifications")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<StaffOrderNotificationDto>>>(200)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<StaffOrderNotificationDto>>>> Notifications(CancellationToken ct)=>ApiOk(await sender.Send(new StaffOrderNotificationsQuery(),ct));
    [HttpGet("orders")]
    [ProducesResponseType<ApiResponse<PageResult<FulfillmentOrderDto>>>(200)]
    public async Task<ActionResult<ApiResponse<PageResult<FulfillmentOrderDto>>>> Orders([FromQuery]int? page,[FromQuery]Guid? orderId,[FromQuery]bool? shippingOnly,CancellationToken ct)=>ApiOk(await sender.Send(new FulfillmentOrdersQuery(page??1,orderId,shippingOnly??false),ct));
    [HttpGet("orders/{id:guid}")]
    public async Task<ActionResult<ApiResponse<StaffOrderDetailDto>>> OrderDetails(Guid id,CancellationToken ct)=>ApiOk(await sender.Send(new StaffOrderDetailsQuery(id),ct));
    [HttpGet("returns/{id:guid}")]
    public async Task<ActionResult<ApiResponse<ReturnRecordDto>>> ReturnDetails(Guid id,CancellationToken ct)=>ApiOk(await sender.Send(new StaffReturnDetailsQuery(id),ct));
    [HttpPut("orders/{id:guid}/status")]
    [ProducesResponseType<ApiResponse<FulfillmentOrderDto>>(200)]
    public async Task<ActionResult<ApiResponse<FulfillmentOrderDto>>> Transition(Guid id,[FromBody]FulfillmentTransitionRequest input,CancellationToken ct)=>ApiOk(await sender.Send(new FulfillmentTransitionCommand(id,Actor,input),ct));
    [HttpGet("returns")]
    [ProducesResponseType<ApiResponse<PageResult<ReturnRecordDto>>>(200)]
    public async Task<ActionResult<ApiResponse<PageResult<ReturnRecordDto>>>> Returns([FromQuery]int? page,CancellationToken ct)=>ApiOk(await sender.Send(new ReturnRecordsQuery(null,page??1),ct));
    [HttpPut("returns/{id:guid}/status")]
    [Authorize(Policy=AuthPolicies.AdminOnly)]
    [ProducesResponseType<ApiResponse<ReturnRecordDto>>(200)]
    public async Task<ActionResult<ApiResponse<ReturnRecordDto>>> ReturnStatus(Guid id,[FromBody]ReturnTransitionInput input,CancellationToken ct)=>ApiOk(await sender.Send(new ReturnTransitionCommand(id,Actor,input),ct));
}
[Route("api/v1/customer/returns")]
[Authorize(Policy=AuthPolicies.CustomerOnly)]
public sealed class CustomerReturnsController(ISender sender):ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<ApiResponse<PageResult<ReturnRecordDto>>>(200)]
    public async Task<ActionResult<ApiResponse<PageResult<ReturnRecordDto>>>> List([FromQuery]int? page,CancellationToken ct)=>ApiOk(await sender.Send(new ReturnRecordsQuery(Actor,page??1),ct));
    [HttpGet("orders/{id:guid}")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ReturnableItemDto>>>(200)]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<ReturnableItemDto>>>> Items(Guid id,CancellationToken ct)=>ApiOk(await sender.Send(new ReturnableItemsQuery(Actor,id),ct));
    [HttpPost]
    [ProducesResponseType<ApiResponse<ReturnRecordDto>>(200)]
    public async Task<ActionResult<ApiResponse<ReturnRecordDto>>> Create([FromBody]RequestReturnInput input,CancellationToken ct)=>ApiOk(await sender.Send(new RequestReturnCommand(Actor,input),ct));
}
