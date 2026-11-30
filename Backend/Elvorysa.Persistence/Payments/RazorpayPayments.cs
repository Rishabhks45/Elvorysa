using System.Text.Json;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Elvorysa.Domain.Fulfillment;
using Elvorysa.Domain.Orders;
using Elvorysa.Persistence.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Elvorysa.Persistence.Payments;

// Existing payment and transaction tables hold a durable create intent before any provider POST.
// All mutation paths acquire the stock lock first and then the gateway configuration lock.
public sealed partial class RazorpayPayments : IRazorpayPayments
{
    private readonly ElvorysaDbContext db;
    private readonly IRazorpayCredentialReader credentials;
    private readonly IRazorpayApi gateway;
    private readonly IOptions<RazorpayCheckoutOptions> options;
    private readonly TimeProvider clock;
    public RazorpayPayments(ElvorysaDbContext db, IRazorpayCredentialReader credentials, IRazorpayApi gateway, IOptions<RazorpayCheckoutOptions> options, TimeProvider clock)
    {
        this.db=db; this.credentials=credentials; this.gateway=gateway; this.options=options; this.clock=clock;
    }
    private const string Provider = "Razorpay";
    private const string IntentType = "RazorpayCreateIntent";
    private sealed record Intent(PaymentGatewayMode Mode, string KeyId, string Receipt);
    private DateTimeOffset Now => clock.GetUtcNow();
    private static GatewayConfigurationException Conflict(string message) => new(message,409);
    private static GatewayConfigurationException Missing() => new("Order or payment not found.",404);
    private async Task Locks(CancellationToken ct)
    {
        await StockWriteLock.AcquireAsync(db,ct);
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(721948564)",ct);
    }
    private PaymentGatewayMode ActiveMode()
    {
        if (!options.Value.Enabled) throw new GatewayConfigurationException("Online checkout is disabled.",503);
        return options.Value.Mode switch {"Test"=>PaymentGatewayMode.Test,"Live"=>PaymentGatewayMode.Live,_=>throw new GatewayConfigurationException("Invalid checkout mode.",503)};
    }
    private async Task<Order> LoadOrder(Guid id, Guid? actor, CancellationToken ct) =>
        await db.Orders.SingleOrDefaultAsync(x=>x.Id==id&&(!actor.HasValue||x.UserId==actor),ct) ?? throw Missing();
    private async Task AssertPayable(Order order,CancellationToken ct)
    {
        if(order.OrderStatus!="Confirmed" || order.PaymentStatus is not ("Pending" or "Authorized") || order.Currency!="INR" || order.UserId is null)
            throw Conflict("Order must be confirmed, unpaid, and owned by a customer.");
        _=RazorpayPaymentRules.ToMinor(order.GrandTotal);
        if(Elvorysa.Persistence.Rewards.RewardLifecycle.Mixed(order))await Elvorysa.Persistence.Rewards.RewardLifecycle.Verify(db,order,options.Value.Mode,ct);
        var items=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==order.Id).ToListAsync(ct);
        if(items.Count==0 || !await db.OrderAddresses.AnyAsync(x=>x.OrderId==order.Id&&x.Type=="Shipping",ct))
            throw Conflict("Order must have items and a shipping address.");
        var ids=items.Select(x=>x.Id).ToArray();
        var balances=await db.InventoryTransactions.AsNoTracking().Where(x=>x.ReferenceType=="OrderItem"&&x.ReferenceId.HasValue&&ids.Contains(x.ReferenceId.Value))
            .GroupBy(x=>new{x.ReferenceId,x.ProductVariantId}).Select(g=>new{g.Key,Reserved=g.Sum(x=>(long)x.ReservedQuantityChange)}).ToListAsync(ct);
        foreach(var item in items)
            if(balances.SingleOrDefault(x=>x.Key.ReferenceId==item.Id&&x.Key.ProductVariantId==item.ProductVariantId)?.Reserved!=item.Quantity)
                throw Conflict("Order does not own the required stock reservation.");
    }
    private async Task<Intent> ReadIntent(Guid paymentId,CancellationToken ct)
    {
        var raw=await db.PaymentTransactions.AsNoTracking().Where(x=>x.PaymentId==paymentId&&x.Type==IntentType).Select(x=>x.ResponseJson).SingleOrDefaultAsync(ct);
        try{return raw is not null ? JsonSerializer.Deserialize<Intent>(raw)??throw Conflict("Missing gateway intent.") : throw Conflict("Missing gateway intent.");}
        catch(JsonException){throw Conflict("Invalid gateway intent.");}
    }
    private async Task<RazorpayCredentials> ReadCredentials(Intent intent,CancellationToken ct)
    {
        if (!string.Equals(options.Value.Mode,intent.Mode.ToString(),StringComparison.Ordinal)) throw Conflict("Payment mode does not match this deployment. Use the matching isolated database and configuration.");
        var result=await credentials.ReadAsync(intent.Mode,ct);
        if(result.KeyId!=intent.KeyId)throw Conflict("Gateway credentials changed. Reconcile with the original account configuration before continuing.");
        return result;
    }
    private static RazorpayCheckoutSession Checkout(Payment p,Intent i)=>new(p.OrderId,p.Id,i.Mode,i.KeyId,p.GatewayOrderId??throw Conflict("Gateway order creation requires recovery."),RazorpayPaymentRules.ToMinor(p.Amount),p.Currency);
    private static RazorpayPaymentStatus Status(Payment p,Intent i)=>new(p.OrderId,p.Id,i.Mode,p.GatewayOrderId??"",p.TransactionId,p.Amount,p.Currency,p.Status);
    public async Task<RazorpayCheckoutSession> CreateAsync(Guid orderId,Guid actor,CancellationToken ct)
    {
        var mode=ActiveMode();
        Guid paymentId;Intent intent;RazorpayCredentials keys;long amount;
        await using(var tx=await db.Database.BeginTransactionAsync(ct))
        {
            await Locks(ct);
            var order=await LoadOrder(orderId,actor,ct);
            if(order.CancellationRequestedAt.HasValue)throw Conflict("Cancellation requested. Withdraw the request before starting another payment.");
            await AssertPayable(order,ct);
            var existing=await db.Payments.Where(x=>x.OrderId==orderId).ToListAsync(ct);
            if(existing.Count>0)
            {
                if(existing.Count!=1||existing[0].Gateway!=Provider||existing[0].Status is not ("Pending" or "Authorized"))throw Conflict("Order already has a payment or requires payment review.");
                var previous=existing[0];var saved=await ReadIntent(previous.Id,ct);
                if(saved.Mode!=mode||previous.Amount!=order.GrandTotal)throw Conflict("Existing payment mode or amount differs.");
                _=await ReadCredentials(saved,ct);
                if(previous.GatewayOrderId is null)throw Conflict("Gateway creation is pending or uncertain. An administrator must recover it; no second order will be created.");
                await tx.CommitAsync(ct);return Checkout(previous,saved);
            }
            keys=await credentials.ReadAsync(mode,ct);
            amount=RazorpayPaymentRules.ToMinor(order.GrandTotal);
            var payment=new Payment{OrderId=order.Id,Method="Online",Gateway=Provider,Amount=order.GrandTotal,Currency="INR",Status="Pending",CreatedAt=Now};
            paymentId=payment.Id;intent=new(mode,keys.KeyId,paymentId.ToString("N"));
            db.Payments.Add(payment);
            db.PaymentTransactions.Add(new PaymentTransaction{PaymentId=paymentId,Type=IntentType,GatewayReference=intent.Receipt,Amount=payment.Amount,Status="Pending",ResponseJson=JsonSerializer.Serialize(intent),CreatedAt=Now});
            await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        }
        // Never automatically retry this POST, even after a timeout or process crash.
        db.ChangeTracker.Clear(); // reload persisted state after the network call, not stale tracked rows
        var remote=await gateway.CreateOrderAsync(keys,amount,intent.Receipt,ct);
        RazorpayPaymentRules.ValidateOrder(remote,amount,intent.Receipt);
        return await AttachOrder(paymentId,remote,intent,ct);
    }
    private async Task<RazorpayCheckoutSession> AttachOrder(Guid paymentId,GatewayOrder remote,Intent intent,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);await Locks(ct);
        var p=await db.Payments.SingleOrDefaultAsync(x=>x.Id==paymentId&&x.Gateway==Provider,ct)??throw Missing();
        var order=await LoadOrder(p.OrderId,null,ct);await AssertPayable(order,ct);
        if(p.Amount!=order.GrandTotal||p.Status is not ("Pending" or "Authorized"))throw Conflict("Order payment changed.");
        RazorpayPaymentRules.ValidateOrder(remote,RazorpayPaymentRules.ToMinor(p.Amount),intent.Receipt);
        if(p.GatewayOrderId is not null&&p.GatewayOrderId!=remote.Id)throw Conflict("A different gateway order is already linked.");
        if(await db.Payments.AnyAsync(x=>x.Id!=p.Id&&x.Gateway==Provider&&x.GatewayOrderId==remote.Id,ct))throw Conflict("Gateway order already linked.");
        if(p.GatewayOrderId is null)
        {
            p.GatewayOrderId=remote.Id;p.UpdatedAt=Now;
            db.PaymentTransactions.Add(new PaymentTransaction{PaymentId=p.Id,Type="RazorpayOrderCreated",GatewayReference=remote.Id,Amount=p.Amount,Status="Succeeded",CreatedAt=Now});
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);return Checkout(p,intent);
    }
    public async Task<RazorpayCheckoutSession> RecoverAsync(Guid paymentId,string gatewayOrderId,CancellationToken ct)
    {
        var p=await db.Payments.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==paymentId&&x.Gateway==Provider,ct)??throw Missing();
        var intent=await ReadIntent(p.Id,ct);var keys=await ReadCredentials(intent,ct);
        var remote=await gateway.GetOrderAsync(keys,gatewayOrderId,ct);
        return await AttachOrder(p.Id,remote,intent,ct);
    }
    public async Task<RazorpayPaymentStatus> VerifyAsync(Guid orderId,Guid actor,VerifyRazorpayPaymentRequest input,CancellationToken ct)
    {
        var order=await db.Orders.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==orderId&&x.UserId==actor,ct)??throw Missing();
        var p=await db.Payments.AsNoTracking().SingleOrDefaultAsync(x=>x.OrderId==order.Id&&x.Gateway==Provider,ct)??throw Missing();
        var intent=await ReadIntent(p.Id,ct);var keys=await ReadCredentials(intent,ct);
        if(p.GatewayOrderId is null||p.GatewayOrderId!=input.RazorpayOrderId||!RazorpayPaymentRules.VerifyCheckout(p.GatewayOrderId,input.RazorpayPaymentId,input.RazorpaySignature,keys.KeySecret))
            throw new GatewayConfigurationException("Invalid checkout signature.",400);
        return await ReconcileAsync(p.Id,input.RazorpayPaymentId,ct);
    }
    public async Task<RazorpayPaymentStatus> ReconcileAsync(Guid paymentId,string gatewayPaymentId,CancellationToken ct)
    {
        var before=await db.Payments.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==paymentId&&x.Gateway==Provider,ct)??throw Missing();
        if(before.GatewayOrderId is null)throw Conflict("Recover the gateway order first.");
        var intent=await ReadIntent(before.Id,ct);var keys=await ReadCredentials(intent,ct);
        var remote=await gateway.GetPaymentAsync(keys,gatewayPaymentId,ct);
        RazorpayPaymentRules.ValidatePayment(remote,gatewayPaymentId,before.GatewayOrderId,RazorpayPaymentRules.ToMinor(before.Amount));
        if(remote.Status=="captured"&&remote.Captured)
        {
            var remoteOrder=await gateway.GetOrderAsync(keys,before.GatewayOrderId,ct);
            RazorpayPaymentRules.ValidateOrder(remoteOrder,RazorpayPaymentRules.ToMinor(before.Amount),intent.Receipt);
            if(remoteOrder.Id!=before.GatewayOrderId||remoteOrder.Status!="paid")throw Conflict("Gateway order is not paid yet.");
        }
        await using var tx=await db.Database.BeginTransactionAsync(ct);await Locks(ct);
        var p=await db.Payments.SingleAsync(x=>x.Id==paymentId,ct);var order=await LoadOrder(p.OrderId,null,ct);
        if(p.GatewayOrderId!=before.GatewayOrderId||p.Amount!=before.Amount||p.Amount!=order.GrandTotal||p.Currency!="INR")throw Conflict("Local payment changed.");
        var alreadyPaid=p.Status=="Paid"&&p.TransactionId==remote.Id&&remote.Status=="captured"&&remote.Captured;
        // An older failed attempt can arrive after a different attempt settled the order.
        // Record only the verified failed attempt; never regress a settled payment or release stock.
        var settledFailedAttempt=p.Status is ("Paid" or "PartiallyRefunded" or "Refunded") &&
            order.PaymentStatus==p.Status && p.TransactionId is not null && p.TransactionId!=remote.Id &&
            remote.Status=="failed" && !remote.Captured;
        if(!alreadyPaid&&!settledFailedAttempt)
        {
            if(p.Status is not ("Pending" or "Authorized"))throw Conflict("Payment is already settled or requires manual review.");
            await AssertPayable(order,ct);
        }
        if(await db.Payments.AnyAsync(x=>x.Id!=p.Id&&x.Gateway==Provider&&x.TransactionId==remote.Id,ct))throw Conflict("Gateway payment already linked.");
        string? type=null;
        if(remote.Status=="captured"&&remote.Captured)
        {
            if(!alreadyPaid){p.Status=order.PaymentStatus="Paid";p.TransactionId=remote.Id;p.PaidAt=Now;
                if(intent.Mode==PaymentGatewayMode.Live)Elvorysa.Persistence.Settings.EmailOutboxWriter.Order(db,"PAYMENT_CONFIRMED",order,p.Id.ToString("N"),Now,("Amount",Elvorysa.Persistence.Settings.EmailOutboxWriter.Money(p.Amount)));
            }type="RazorpayCaptured";
        }
        else if(remote.Status=="authorized"&&!remote.Captured)
        {
            p.Status=order.PaymentStatus="Authorized";type="RazorpayAuthorized";
        }
        // A failed attempt does not close a Razorpay order: another attempt may succeed.
        else if(remote.Status=="failed"){type="RazorpayAttemptFailed";}
        else throw Conflict("Gateway payment is not in a recognized payable state.");
        if(!await db.PaymentTransactions.AnyAsync(x=>x.PaymentId==p.Id&&x.Type==type&&x.GatewayReference==remote.Id,ct))
            db.PaymentTransactions.Add(new PaymentTransaction{PaymentId=p.Id,Type=type,GatewayReference=remote.Id,Amount=p.Amount,Status=remote.Status,CreatedAt=Now});
        if(!alreadyPaid&&!settledFailedAttempt)p.UpdatedAt=order.UpdatedAt=Now;
        // Mark only matching payment events whose authoritative current state has been handled.
        var name=intent.Mode.ToString();
        var events=await db.PaymentWebhookEvents.Where(x=>x.Mode==name&&x.Provider==Provider&&x.Status=="Pending"&&x.GatewayPaymentId==remote.Id&&x.GatewayOrderId==p.GatewayOrderId).ToListAsync(ct);
        foreach(var e in events)
        {
            if(e.EventType== "payment.authorized" && p.Status is ("Authorized" or "Paid") ||
               e.EventType is ("payment.captured" or "order.paid") && p.Status=="Paid" ||
               e.EventType=="payment.failed"&&remote.Status=="failed")
            {e.Status="Processed";e.ProcessedAt=Now;}
        }
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return Status(p,intent);
    }
    public async Task<RazorpayOrderReview> ReviewOrderAsync(Guid paymentId,CancellationToken ct)
    {
        var p=await db.Payments.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==paymentId&&x.Gateway==Provider,ct)??throw Missing();
        if(p.GatewayOrderId is null)throw Conflict("Recover the gateway order using its original receipt first.");
        var intent=await ReadIntent(p.Id,ct);var keys=await ReadCredentials(intent,ct);
        var order=await gateway.GetOrderAsync(keys,p.GatewayOrderId,ct);
        RazorpayPaymentRules.ValidateOrder(order,RazorpayPaymentRules.ToMinor(p.Amount),intent.Receipt);
        if(order.Id!=p.GatewayOrderId)throw Conflict("Gateway order mismatch.");
        var attempts=await gateway.GetOrderPaymentsAsync(keys,order.Id,ct);
        var failed=attempts.Count(x=>x.Status=="failed");
        if(p.Status is "Paid" or "PartiallyRefunded" or "Refunded")return new(order.Status,attempts.Count,failed,"Already settled locally; review any cancellation with support.");
        var captured=attempts.Where(x=>x.Status=="captured"&&x.Captured).ToArray();
        if(captured.Length>1)throw Conflict("Multiple captured payments require manual reconciliation.");
        if(captured.Length==1)
        {
            await ReconcileAsync(p.Id,captured[0].Id,ct);
            return new(order.Status,attempts.Count,failed,"Capture reconciled. Any cancellation hold remains active.");
        }
        var authorized=attempts.Where(x=>x.Status=="authorized"&&!x.Captured).ToArray();
        if(authorized.Length==1)
        {
            await ReconcileAsync(p.Id,authorized[0].Id,ct);
            return new(order.Status,attempts.Count,failed,"Authorization reconciled; hold remains.");
        }
        // An attempted/created order is not terminal even if every visible
        // attempt failed. Do not release stock or reward reservations here.
        return new(order.Status,attempts.Count,failed,"Non-payment is not terminally verified; keep reservations held.");
    }
    public async Task<RazorpayPaymentStatus> StatusAsync(Guid orderId,Guid actor,CancellationToken ct)
    {
        if(!await db.Orders.AnyAsync(x=>x.Id==orderId&&x.UserId==actor,ct))throw Missing();
        var p=await db.Payments.AsNoTracking().SingleOrDefaultAsync(x=>x.OrderId==orderId&&x.Gateway==Provider,ct)??throw Missing();
        return Status(p,await ReadIntent(p.Id,ct));
    }
    public async Task<PageResult<RazorpayPaymentSummary>> ListAsync(RazorpayPaymentSearch search,CancellationToken ct)
    {
        if(search.Page is <1 or >10000||search.PageSize is <1 or >100)throw new GatewayConfigurationException("Invalid pagination.");
        // Sort and page entity columns before constructing the DTO, not its
        // positional record properties (which EF cannot always translate).
        var q=from p in db.Payments.AsNoTracking() join o in db.Orders.AsNoTracking() on p.OrderId equals o.Id
              where p.Gateway==Provider select new {Payment=p,Order=o};
        var count=await q.CountAsync(ct);
        var rows=await q.OrderByDescending(x=>x.Payment.CreatedAt).ThenByDescending(x=>x.Payment.Id)
            .Skip((search.Page-1)*search.PageSize).Take(search.PageSize)
            .Select(x=>new RazorpayPaymentSummary(x.Payment.Id,x.Payment.OrderId,x.Order.OrderNumber,x.Payment.Status,
                x.Payment.Amount,x.Payment.Currency,x.Payment.GatewayOrderId,x.Payment.TransactionId,x.Payment.CreatedAt,x.Order.CancellationRequestedAt))
            .ToListAsync(ct);
        var ids=rows.Select(x=>x.PaymentId).ToArray();
        var intents=await db.PaymentTransactions.AsNoTracking().Where(x=>ids.Contains(x.PaymentId)&&x.Type==IntentType)
            .Select(x=>new{x.PaymentId,x.ResponseJson}).ToListAsync(ct);
        var byPayment=intents.ToLookup(x=>x.PaymentId);
        return new(rows.Select(row=>row with{Mode=ListMode(byPayment[row.PaymentId].Select(x=>x.ResponseJson).ToArray())}).ToArray(),count,search.Page,search.PageSize);
    }
    private static PaymentGatewayMode? ListMode(string?[] values)
    {
        if(values.Length!=1||values[0] is null)return null;
        try
        {
            using var json=JsonDocument.Parse(values[0]!);
            if(json.RootElement.ValueKind==JsonValueKind.Object&&json.RootElement.TryGetProperty("Mode",out var mode)&&
                mode.ValueKind==JsonValueKind.Number&&mode.TryGetInt32(out var number)&&Enum.IsDefined(typeof(PaymentGatewayMode),number))
                return (PaymentGatewayMode)number;
        }
        catch(JsonException){}
        return null;
    }
}
