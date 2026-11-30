using MediatR;

namespace Elvorysa.Application.Payments;

public interface IPaymentMaintenanceReader
{
    Task<IReadOnlyList<Guid>> PendingWebhookIds(string mode, int offset, int limit, CancellationToken ct);
    Task<string?> PendingWebhookType(Guid eventId, CancellationToken ct);
    Task<int?> ClaimWebhook(Guid eventId,CancellationToken ct);
    Task FinishWebhook(Guid eventId,int attempt,string reason,CancellationToken ct);
    Task<IReadOnlyList<Guid>> ExpiredUnpaidOrderIds(DateTimeOffset cutoff, int limit, CancellationToken ct);
}

public sealed record PendingRazorpayWebhookIdsQuery(string Mode, int Offset, int Limit) : IRequest<IReadOnlyList<Guid>>;
public sealed record ExpiredUnpaidOrderIdsQuery(DateTimeOffset Cutoff, int Limit) : IRequest<IReadOnlyList<Guid>>;
public sealed record ReconcileRazorpayWebhookCommand(Guid EventId) : IRequest;
public sealed record ExpireUnpaidOrderCommand(Guid OrderId) : IRequest<bool>;

public sealed class PaymentMaintenanceQueries(IPaymentMaintenanceReader reader) :
    IRequestHandler<PendingRazorpayWebhookIdsQuery, IReadOnlyList<Guid>>,
    IRequestHandler<ExpiredUnpaidOrderIdsQuery, IReadOnlyList<Guid>>
{
    public Task<IReadOnlyList<Guid>> Handle(PendingRazorpayWebhookIdsQuery request, CancellationToken ct) =>
        reader.PendingWebhookIds(request.Mode, request.Offset, request.Limit, ct);

    public Task<IReadOnlyList<Guid>> Handle(ExpiredUnpaidOrderIdsQuery request, CancellationToken ct) =>
        reader.ExpiredUnpaidOrderIds(request.Cutoff, request.Limit, ct);
}

public sealed class ReconcileRazorpayWebhookHandler(IPaymentMaintenanceReader reader, IRazorpayPayments payments, IRazorpayRefunds refunds) :
    IRequestHandler<ReconcileRazorpayWebhookCommand>
{
    public async Task Handle(ReconcileRazorpayWebhookCommand request, CancellationToken ct)
    {
        var attempt=await reader.ClaimWebhook(request.EventId,ct);
        if(attempt is null)return;
        var reason="Not yet reconciled";
        try
        {
            var eventType=await reader.PendingWebhookType(request.EventId,ct);
            if(eventType is null)return;
            if(eventType.StartsWith("refund.",StringComparison.Ordinal))
                await refunds.ReconcileEvent(request.EventId,ct);
            else
                await payments.ReconcilePaymentEvent(request.EventId,ct);
        }
        catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}
        catch(Exception ex){reason=ex.GetType().Name;throw;}
        finally
        {
            if(!ct.IsCancellationRequested)await reader.FinishWebhook(request.EventId,attempt.Value,reason,ct);
        }
    }
}

public sealed class ExpireUnpaidOrderHandler(IFulfillmentService fulfillment) : IRequestHandler<ExpireUnpaidOrderCommand, bool>
{
    public Task<bool> Handle(ExpireUnpaidOrderCommand request, CancellationToken ct) =>
        fulfillment.CancelUnstarted(request.OrderId, ct);
}
