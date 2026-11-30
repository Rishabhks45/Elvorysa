using System.Security.Cryptography;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Elvorysa.Domain.Fulfillment;
using Microsoft.EntityFrameworkCore;

namespace Elvorysa.Persistence.Payments;

public sealed class RazorpayWebhookInbox(ElvorysaDbContext db, IGatewaySecretProtector protector, TimeProvider clock) : IRazorpayWebhookInbox
{
    public async Task<WebhookReceipt> ReceiveAsync(PaymentGatewayMode mode, string eventId, string signature, byte[] rawBody, CancellationToken ct)
    {
        if (!Enum.IsDefined(mode) || string.IsNullOrWhiteSpace(eventId) || eventId.Length > 200 || eventId.Any(char.IsControl) || rawBody.Length is 0 or > 262144)
            throw new GatewayConfigurationException("Invalid webhook request.");
        var name = mode.ToString();
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Same lock as configuration writes; dedup check and insert are atomic.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(721948564)", ct);
        var config = await db.PaymentGatewayConfigurations.AsNoTracking().SingleOrDefaultAsync(x => x.Provider == "Razorpay" && x.Mode == name, ct);
        if (string.IsNullOrEmpty(config?.WebhookSecretEncrypted)) throw new GatewayConfigurationException("Webhook is not configured.", 503);
        var context = $"Elvorysa:PaymentGateway:Razorpay:{name}:webhook";
        var now = clock.GetUtcNow();
        var verified = RazorpayWebhookSignature.Verify(rawBody, signature, protector.Unprotect(config.WebhookSecretEncrypted, context));
        if (!verified && config.PreviousWebhookSecretExpiresAt > now && config.PreviousWebhookSecretEncrypted is { Length: > 0 } previous)
            verified = RazorpayWebhookSignature.Verify(rawBody, signature, protector.Unprotect(previous, context));
        if (!verified) throw new GatewayConfigurationException("Invalid webhook signature.", 401);

        var metadata = RazorpayEventParser.Parse(rawBody);
        if (config.WebhookAccountId is not null && !string.Equals(config.WebhookAccountId, metadata.AccountId, StringComparison.Ordinal))
            throw new GatewayConfigurationException("Unexpected webhook account.", 401);

        var hash = Convert.ToHexString(SHA256.HashData(rawBody));
        var existing = await db.PaymentWebhookEvents.AsNoTracking().SingleOrDefaultAsync(x => x.Provider == "Razorpay" && x.Mode == name && x.EventId == eventId, ct);
        if (existing is not null && existing.PayloadHash != hash)
            throw new GatewayConfigurationException("Webhook event ID conflicts with a previous delivery.", 409);
        // The event-id header is not part of the body signature. Also deduplicate
        // identical signed bodies even if a different header is replayed.
        if (existing is not null || await db.PaymentWebhookEvents.AnyAsync(x => x.Provider == "Razorpay" && x.Mode == name && x.PayloadHash == hash, ct))
        {
            await tx.CommitAsync(ct);
            return new(true);
        }
        db.PaymentWebhookEvents.Add(new PaymentWebhookEvent
        {
            Provider = "Razorpay", Mode = name, EventId = eventId, EventType = metadata.EventType, PayloadHash = hash,
            AccountId = metadata.AccountId, GatewayOrderId = metadata.OrderId, GatewayPaymentId = metadata.PaymentId,
            GatewayRefundId = metadata.RefundId, AmountMinor = metadata.AmountMinor, Currency = metadata.Currency,
            EntityStatus = metadata.EntityStatus, ProviderCreatedAt = metadata.CreatedAt, ReceivedAt = now,
            Status = metadata.IsSupported ? "Pending" : "Ignored"
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        // Acknowledge durable ingestion, NOT payment settlement. A later payment
        // reconciler must fetch authoritative provider state before fulfillment.
        return new(false);
    }

    public async Task<bool> RetryAsync(Guid eventId,Guid actor,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var count=await db.PaymentWebhookEvents.Where(e=>e.Id==eventId&&e.Provider=="Razorpay"&&e.Status=="Failed")
            .ExecuteUpdateAsync(s=>s.SetProperty(e=>e.Status,"Pending").SetProperty(e=>e.AttemptCount,0)
                .SetProperty(e=>e.NextAttemptAt,(DateTimeOffset?)null).SetProperty(e=>e.LastError,(string?)null),ct);
        if(count!=1)throw new GatewayConfigurationException("Only failed webhook events can be requeued.",409);
        db.UserActivityLogs.Add(new Elvorysa.Domain.Identity.UserActivityLog{UserId=actor,EntityName="PaymentWebhookEvent",EntityId=eventId,Action="RazorpayWebhookRequeued",CreatedAt=clock.GetUtcNow()});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return true;
    }

    public async Task<PageResult<RazorpayWebhookEventDto>> ListAsync(WebhookEventSearch search, CancellationToken ct)
    {
        if (search.Page is < 1 or > 10000 || search.PageSize is < 1 or > 100 ||
            (search.Mode.HasValue && !Enum.IsDefined(search.Mode.Value)) ||
            (search.Status is not null && search.Status is not ("Pending" or "Ignored" or "Processed" or "Failed")))
            throw new GatewayConfigurationException("Invalid webhook filters.");
        var q = db.PaymentWebhookEvents.AsNoTracking().Where(x => x.Provider == "Razorpay");
        if (search.Mode.HasValue) { var name = search.Mode.Value.ToString(); q = q.Where(x => x.Mode == name); }
        if (search.Status is not null) q = q.Where(x => x.Status == search.Status);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.ReceivedAt).ThenByDescending(x => x.Id).Skip((search.Page - 1) * search.PageSize).Take(search.PageSize)
            .Select(x => new RazorpayWebhookEventDto(x.Id, x.Mode, x.EventId, x.EventType, x.AccountId, x.GatewayOrderId, x.GatewayPaymentId, x.GatewayRefundId, x.AmountMinor, x.Currency, x.EntityStatus, x.ProviderCreatedAt, x.ReceivedAt, x.Status, x.ProcessedAt,x.AttemptCount,x.NextAttemptAt,x.LastError)).ToListAsync(ct);
        return new(rows, total, search.Page, search.PageSize);
    }
}
