using Elvorysa.Contracts;
using MediatR;
namespace Elvorysa.Application.Payments;
public interface IFulfillmentService
{
    Task<IReadOnlyList<StaffOrderNotificationDto>> Notifications(CancellationToken ct);
    Task<PageResult<FulfillmentOrderDto>> Orders(int page,CancellationToken ct,Guid? orderId=null,bool shippingOnly=false);
    Task<StaffOrderDetailDto> OrderDetails(Guid id,CancellationToken ct);
    Task<ReturnRecordDto> ReturnDetails(Guid id,CancellationToken ct);
    Task<FulfillmentOrderDto> Transition(Guid orderId,Guid actor,FulfillmentTransitionRequest request,CancellationToken ct);
    Task<IReadOnlyList<ReturnableItemDto>> Returnable(Guid actor,Guid orderId,CancellationToken ct);
    Task<ReturnRecordDto> RequestReturn(Guid actor,RequestReturnInput request,CancellationToken ct);
    Task<PageResult<ReturnRecordDto>> Returns(Guid? actor,int page,CancellationToken ct);
    Task<ReturnRecordDto> TransitionReturn(Guid id,Guid actor,ReturnTransitionInput request,CancellationToken ct);
    Task<bool> CancelUnstarted(Guid orderId,CancellationToken ct);
    Task<bool> WithdrawCancellation(Guid orderId,Guid actor,CancellationToken ct);
    Task<bool> CancelCustomerUnstarted(Guid orderId,Guid actor,CancellationToken ct);
}
public sealed record WithdrawCancellationCommand(Guid OrderId,Guid Actor):IRequest<bool>;
public sealed record CancelCustomerOrderCommand(Guid OrderId,Guid Actor):IRequest<bool>;
public sealed record StaffOrderNotificationsQuery:IRequest<IReadOnlyList<StaffOrderNotificationDto>>;
public sealed record StaffOrderDetailsQuery(Guid Id):IRequest<StaffOrderDetailDto>;
public sealed record StaffReturnDetailsQuery(Guid Id):IRequest<ReturnRecordDto>;
public sealed record FulfillmentOrdersQuery(int Page,Guid? OrderId=null,bool ShippingOnly=false):IRequest<PageResult<FulfillmentOrderDto>>;
public sealed record FulfillmentTransitionCommand(Guid Id,Guid Actor,FulfillmentTransitionRequest Input):IRequest<FulfillmentOrderDto>;
public sealed record ReturnableItemsQuery(Guid Actor,Guid OrderId):IRequest<IReadOnlyList<ReturnableItemDto>>;
public sealed record RequestReturnCommand(Guid Actor,RequestReturnInput Input):IRequest<ReturnRecordDto>;
public sealed record ReturnRecordsQuery(Guid? Actor,int Page):IRequest<PageResult<ReturnRecordDto>>;
public sealed record ReturnTransitionCommand(Guid Id,Guid Actor,ReturnTransitionInput Input):IRequest<ReturnRecordDto>;
public sealed class FulfillmentHandlers(IFulfillmentService service):
    IRequestHandler<WithdrawCancellationCommand,bool>,IRequestHandler<CancelCustomerOrderCommand,bool>,
    IRequestHandler<StaffOrderNotificationsQuery,IReadOnlyList<StaffOrderNotificationDto>>,
    IRequestHandler<StaffOrderDetailsQuery,StaffOrderDetailDto>,IRequestHandler<StaffReturnDetailsQuery,ReturnRecordDto>,
    IRequestHandler<FulfillmentOrdersQuery,PageResult<FulfillmentOrderDto>>,
    IRequestHandler<FulfillmentTransitionCommand,FulfillmentOrderDto>,
    IRequestHandler<ReturnableItemsQuery,IReadOnlyList<ReturnableItemDto>>,
    IRequestHandler<RequestReturnCommand,ReturnRecordDto>,
    IRequestHandler<ReturnRecordsQuery,PageResult<ReturnRecordDto>>,
    IRequestHandler<ReturnTransitionCommand,ReturnRecordDto>
{
    public Task<bool> Handle(WithdrawCancellationCommand x,CancellationToken ct)=>service.WithdrawCancellation(x.OrderId,x.Actor,ct);
    public Task<bool> Handle(CancelCustomerOrderCommand x,CancellationToken ct)=>service.CancelCustomerUnstarted(x.OrderId,x.Actor,ct);
    public Task<IReadOnlyList<StaffOrderNotificationDto>> Handle(StaffOrderNotificationsQuery x,CancellationToken ct)=>service.Notifications(ct);
    public Task<StaffOrderDetailDto> Handle(StaffOrderDetailsQuery x,CancellationToken ct)=>service.OrderDetails(x.Id,ct);
    public Task<ReturnRecordDto> Handle(StaffReturnDetailsQuery x,CancellationToken ct)=>service.ReturnDetails(x.Id,ct);
    public Task<PageResult<FulfillmentOrderDto>> Handle(FulfillmentOrdersQuery x,CancellationToken ct)=>service.Orders(x.Page,ct,x.OrderId,x.ShippingOnly);
    public Task<FulfillmentOrderDto> Handle(FulfillmentTransitionCommand x,CancellationToken ct)=>service.Transition(x.Id,x.Actor,x.Input,ct);
    public Task<IReadOnlyList<ReturnableItemDto>> Handle(ReturnableItemsQuery x,CancellationToken ct)=>service.Returnable(x.Actor,x.OrderId,ct);
    public Task<ReturnRecordDto> Handle(RequestReturnCommand x,CancellationToken ct)=>service.RequestReturn(x.Actor,x.Input,ct);
    public Task<PageResult<ReturnRecordDto>> Handle(ReturnRecordsQuery x,CancellationToken ct)=>service.Returns(x.Actor,x.Page,ct);
    public Task<ReturnRecordDto> Handle(ReturnTransitionCommand x,CancellationToken ct)=>service.TransitionReturn(x.Id,x.Actor,x.Input,ct);
}
