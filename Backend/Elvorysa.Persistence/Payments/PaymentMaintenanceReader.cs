using Elvorysa.Application.Payments;
using Microsoft.EntityFrameworkCore;

namespace Elvorysa.Persistence.Payments;

public sealed class PaymentMaintenanceReader(ElvorysaDbContext db,TimeProvider? clock=null) : IPaymentMaintenanceReader
{
    private DateTimeOffset Now=>(clock??TimeProvider.System).GetUtcNow();
    private const int MaxAttempts=8;

    public async Task<IReadOnlyList<Guid>> PendingWebhookIds(string mode,int offset,int limit,CancellationToken ct)
    {
        var now=Now;
        await db.PaymentWebhookEvents.Where(e=>e.Provider=="Razorpay"&&e.Mode==mode&&e.Status=="Pending"&&
            e.AttemptCount>=MaxAttempts&&(e.NextAttemptAt==null||e.NextAttemptAt<=now))
            .ExecuteUpdateAsync(s=>s.SetProperty(e=>e.Status,"Failed").SetProperty(e=>e.LastError,"Retry limit reached")
                .SetProperty(e=>e.NextAttemptAt,(DateTimeOffset?)null),ct);
        return await db.PaymentWebhookEvents.AsNoTracking()
            .Where(e=>e.Provider=="Razorpay"&&e.Mode==mode&&e.Status=="Pending"&&e.AttemptCount<MaxAttempts&&
                (e.NextAttemptAt==null||e.NextAttemptAt<=now))
            .OrderBy(e=>e.ReceivedAt).ThenBy(e=>e.Id).Skip(offset).Take(limit).Select(e=>e.Id).ToListAsync(ct);
    }

    public async Task<int?> ClaimWebhook(Guid eventId,CancellationToken ct)
    {
        var now=Now;var lease=now.AddMinutes(5);
        var attempt=await db.PaymentWebhookEvents.AsNoTracking().Where(e=>e.Id==eventId&&e.Status=="Pending"&&
            e.AttemptCount<MaxAttempts&&(e.NextAttemptAt==null||e.NextAttemptAt<=now))
            .Select(e=>(int?)e.AttemptCount).SingleOrDefaultAsync(ct);
        if(attempt is null)return null;
        var next=attempt.Value+1;
        var claimed=await db.PaymentWebhookEvents.Where(e=>e.Id==eventId&&e.Status=="Pending"&&e.AttemptCount==attempt.Value&&
            (e.NextAttemptAt==null||e.NextAttemptAt<=now))
            .ExecuteUpdateAsync(s=>s.SetProperty(e=>e.AttemptCount,next).SetProperty(e=>e.NextAttemptAt,(DateTimeOffset?)lease),ct);
        return claimed==1?next:null;
    }

    public async Task FinishWebhook(Guid eventId,int attempt,string reason,CancellationToken ct)
    {
        var delay=Now.AddMinutes(Math.Min(240,Math.Pow(2,attempt)));
        reason=reason.Length>100?reason[..100]:reason;
        await db.PaymentWebhookEvents.Where(e=>e.Id==eventId&&e.AttemptCount==attempt&&e.Status=="Pending")
            .ExecuteUpdateAsync(s=>s.SetProperty(e=>e.Status,attempt>=MaxAttempts?"Failed":"Pending")
                .SetProperty(e=>e.LastError,reason).SetProperty(e=>e.NextAttemptAt,attempt>=MaxAttempts?(DateTimeOffset?)null:delay),ct);
        await db.PaymentWebhookEvents.Where(e=>e.Id==eventId&&e.AttemptCount==attempt&&e.Status=="Processed")
            .ExecuteUpdateAsync(s=>s.SetProperty(e=>e.LastError,(string?)null).SetProperty(e=>e.NextAttemptAt,(DateTimeOffset?)null),ct);
    }

    public Task<string?> PendingWebhookType(Guid eventId, CancellationToken ct) =>
        db.PaymentWebhookEvents.AsNoTracking()
            .Where(e => e.Id == eventId && e.Status == "Pending")
            .Select(e => e.EventType).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<Guid>> ExpiredUnpaidOrderIds(DateTimeOffset cutoff, int limit, CancellationToken ct) =>
        await db.Orders.AsNoTracking()
            .Where(o => o.OrderNumber.StartsWith("EL-") && o.OrderStatus == "Confirmed" &&
                o.PaymentStatus == "Pending" && o.PlacedAt <= cutoff && !db.Payments.Any(p => p.OrderId == o.Id))
            .OrderBy(o => o.PlacedAt).Take(limit).Select(o => o.Id).ToListAsync(ct);
}
