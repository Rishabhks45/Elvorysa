using Elvorysa.Contracts;
using MediatR;
namespace Elvorysa.Application.Payments;
public sealed record GatewayRefund(string Id,string PaymentId,long Amount,string Currency,string Receipt,string Status);
public interface IRazorpayRefunds
{
    Task<RazorpayRefundDto> Create(Guid returnId,Guid actor,decimal expectedAmount,CancellationToken ct);
    Task<RazorpayRefundDto> Recover(Guid refundId,string gatewayRefundId,CancellationToken ct);
    Task<PageResult<RefundEligibleReturn>> Eligible(int page,CancellationToken ct);
    Task ReconcileEvent(Guid eventId,CancellationToken ct);
}
public sealed record CreateRefundCommand(Guid ReturnId,Guid Actor,decimal ExpectedAmount):IRequest<RazorpayRefundDto>;
public sealed record RecoverRefundCommand(Guid RefundId,string GatewayRefundId):IRequest<RazorpayRefundDto>;
public sealed record EligibleRefundsQuery(int Page):IRequest<PageResult<RefundEligibleReturn>>;
public sealed class RefundHandlers(IRazorpayRefunds service):
    IRequestHandler<CreateRefundCommand,RazorpayRefundDto>,IRequestHandler<RecoverRefundCommand,RazorpayRefundDto>,IRequestHandler<EligibleRefundsQuery,PageResult<RefundEligibleReturn>>
{
    public Task<RazorpayRefundDto> Handle(CreateRefundCommand x,CancellationToken ct)=>service.Create(x.ReturnId,x.Actor,x.ExpectedAmount,ct);
    public Task<RazorpayRefundDto> Handle(RecoverRefundCommand x,CancellationToken ct)=>service.Recover(x.RefundId,x.GatewayRefundId,ct);
    public Task<PageResult<RefundEligibleReturn>> Handle(EligibleRefundsQuery x,CancellationToken ct)=>service.Eligible(x.Page,ct);
}
