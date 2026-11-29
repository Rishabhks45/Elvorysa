using Elvorysa.Application.Payments;
using Microsoft.EntityFrameworkCore;

namespace Elvorysa.Persistence.Payments;

public sealed class PaymentMaintenanceReader(ElvorysaDbContext db) : IPaymentMaintenanceReader
{
    public async Task<IReadOnlyList<Guid>> PendingWebhookIds(string mode, int offset, int limit, CancellationToken ct) =>
        await db.PaymentWebhookEvents.AsNoTracking()
            .Where(e => e.Provider == "Razorpay" && e.Mode == mode && e.Status == "Pending")
            .OrderBy(e => e.ReceivedAt).ThenBy(e => e.Id)
            .Skip(offset).Take(limit).Select(e => e.Id).ToListAsync(ct);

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
