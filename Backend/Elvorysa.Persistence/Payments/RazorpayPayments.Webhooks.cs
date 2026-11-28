using Elvorysa.Application.Payments;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence.Payments;
public sealed partial class RazorpayPayments
{
    public async Task ReconcilePaymentEvent(Guid id,CancellationToken ct)
    {
        var e=await db.PaymentWebhookEvents.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.Status=="Pending",ct);
        if(e is null||e.Provider!=Provider||e.Mode!=options.Value.Mode||e.GatewayOrderId is null)return;
        var payment=await db.Payments.AsNoTracking().SingleOrDefaultAsync(x=>x.Gateway==Provider&&x.GatewayOrderId==e.GatewayOrderId,ct);
        if(payment is null)return; // unmatched events stay pending for recovery
        var intent=await ReadIntent(payment.Id,ct);if(intent.Mode.ToString()!=e.Mode)return;
        var idToVerify=e.GatewayPaymentId;
        if(idToVerify is null&&e.EventType=="order.paid")
        {
            var keys=await ReadCredentials(intent,ct);
            var candidates=(await gateway.GetOrderPaymentsAsync(keys,e.GatewayOrderId,ct)).Where(x=>x.Captured&&x.Status=="captured"&&x.Amount==RazorpayPaymentRules.ToMinor(payment.Amount)).ToArray();
            if(candidates.Length!=1)return;
            idToVerify=candidates[0].Id;
        }
        if(idToVerify is null)return;
        var result=await ReconcileAsync(payment.Id,idToVerify,ct);
        if(e.EventType=="order.paid"&&result.Status=="Paid")
        {
            await using var tx=await db.Database.BeginTransactionAsync(ct);await Locks(ct);
            var current=await db.PaymentWebhookEvents.SingleAsync(x=>x.Id==id,ct);
            if(current.Status=="Pending"){current.Status="Processed";current.ProcessedAt=Now;await db.SaveChangesAsync(ct);}
            await tx.CommitAsync(ct);
        }
    }
}
