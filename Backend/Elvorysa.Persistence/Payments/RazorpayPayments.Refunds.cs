using Elvorysa.Application.Payments;
using Elvorysa.Application.Rewards;
using Elvorysa.Persistence.Rewards;
using System.Text.Json;
using Elvorysa.Contracts;
using Elvorysa.Domain.Fulfillment;
using Elvorysa.Domain.Returns;
using Microsoft.EntityFrameworkCore;

namespace Elvorysa.Persistence.Payments;

public sealed partial class RazorpayPayments : IRazorpayRefunds
{
    private static RazorpayRefundDto RefundDto(Refund r)=>new(r.Id,r.ReturnRequestId,r.PaymentId!.Value,TotalRefund(r),r.Status,r.GatewayRefundId,r.RefundedAt);
    private static decimal TotalRefund(Refund refund)
        =>refund.TenderAllocationJson is null?refund.Amount:ReadRefundPlan(refund).Lines.Sum(x=>x.Payable);
    private static TenderAllocationSnapshot ReadRefundPlan(Refund refund)
    {
        TenderAllocationSnapshot? plan;
        try{plan=JsonSerializer.Deserialize<TenderAllocationSnapshot>(refund.TenderAllocationJson??"null");}
        catch(JsonException){throw Conflict("Invalid refund tender plan.");}
        if(plan is null||plan.Version!=1||plan.Lines is null||plan.Lines.Length==0||
            plan.Lines.Any(x=>x is null||x.OrderItemId is null||x.Tender is null||x.Tender.Total!=x.Payable||x.Tender.Amounts().Any(v=>v<0||decimal.Round(v,2)!=v) )||
            (refund.Method=="StoreCredits"?plan.Lines.Sum(x=>x.Payable)!=refund.Amount||plan.Lines.Any(x=>x.Tender.Gateway!=0||x.Tender.Loyalty!=0):plan.Lines.Sum(x=>x.Tender.Gateway)!=refund.Amount))throw Conflict("Refund tender plan does not reconcile.");
        return plan;
    }
    private static RewardTender ReadReturnSplit(ReturnItem item)
    {
        RewardTender? split;
        try{split=JsonSerializer.Deserialize<RewardTender>(item.TenderAllocationJson??"null");}
        catch(JsonException){throw Conflict("Invalid inspected tender split.");}
        if(split is null||split.Total!=item.RefundAmount||split.Gateway<0||split.Amounts().Any(v=>v<0||decimal.Round(v,2)!=v))
            throw Conflict("Inspected return tender split does not reconcile.");
        return split;
    }
    private static long RefundMinor(decimal amount)
    {
        if(amount<=0||amount>long.MaxValue/100m||decimal.Round(amount,2)!=amount)throw Conflict("Invalid refund amount.");
        return checked((long)(amount*100m));
    }
    private async Task<decimal> EligibleAmount(ReturnRequest request,CancellationToken ct)
    {
        if(request.Status!="Inspected"||request.ApprovedBy is null||request.ApprovedAt is null)throw Conflict("An approved, inspected return is required.");
        var order=await LoadOrder(request.OrderId,null,ct);
        if(order.OrderStatus is not ("Delivered" or "PartiallyReturned" or "Returned")||order.PaymentStatus is not ("Paid" or "PartiallyRefunded"))throw Conflict("Order is not eligible for refund.");
        // Persisted coupon/promotion or component bundle discounts are supported; mixed tender fails closed.
        if((order.BundleSnapshot is null&&(order.Discount>0)!=(order.CouponCode is not null))||(order.BundleSnapshot is not null&&order.CouponCode is not null))throw Conflict("Credit or unsupported discount allocation requires manual review.");
        if(order.BundleSnapshot is not null)
        {
            BundleCheckoutSnapshot? bundle;
            try{bundle=System.Text.Json.JsonSerializer.Deserialize<BundleCheckoutSnapshot>(order.BundleSnapshot);}
            catch(System.Text.Json.JsonException){throw Conflict("Invalid historical bundle snapshot.");}
            var bundleLines=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==order.Id).OrderBy(x=>x.ProductVariantId)
                .Select(x=>new CheckoutQuoteLine(x.ProductVariantId,x.ProductName,x.Sku,x.Quantity,x.UnitPrice,x.TaxRate,x.TaxAmount,x.Total,x.Discount)).ToListAsync(ct);
            if(bundle is null||bundle.Components is null||!BundlePriceRules.Matches(bundle,bundleLines.OrderBy(x=>x.VariantId).ToArray(),order.Subtotal,order.Discount,order.Tax,order.Shipping,order.GrandTotal+order.Wallet+order.GiftCardAmount+order.Loyalty))
                throw Conflict("Bundle order allocation does not reconcile.");
        }
        if(order.CouponCode is not null)
        {
            var snapshots=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==order.Id).ToListAsync(ct);
            if(snapshots.Sum(x=>x.Discount)!=order.Discount||snapshots.Sum(x=>x.Total)+order.Shipping!=order.GrandTotal+order.Wallet+order.GiftCardAmount+order.Loyalty||
                !await db.CouponUsages.AnyAsync(x=>x.OrderId==order.Id&&x.Discount==order.Discount&&x.UserId==order.UserId,ct))
                throw Conflict("Coupon order allocation does not reconcile.");
        }
        TenderAllocationSnapshot? source=null;
        if(RewardLifecycle.Mixed(order))source=await RewardLifecycle.Verify(db,order,options.Value.Mode,ct);
        else if(order.TenderAllocationJson is not null)
        {
            Elvorysa.Application.Rewards.TenderAllocationSnapshot? snapshot;
            try{snapshot=System.Text.Json.JsonSerializer.Deserialize<Elvorysa.Application.Rewards.TenderAllocationSnapshot>(order.TenderAllocationJson);}
            catch(System.Text.Json.JsonException){throw Conflict("Invalid order tender snapshot.");}
            var orderLines=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==order.Id).ToListAsync(ct);
            if(snapshot is null||snapshot.Version!=1||snapshot.Lines is null||snapshot.Lines.Any(x=>x is null||x.Tender is null||x.Payable<0||
                x.Tender.Gateway!=x.Payable||x.Tender.Wallet!=0||x.Tender.Loyalty!=0||x.Tender.GiftCard!=0)||
                snapshot.Lines.Length!=orderLines.Count+1||snapshot.Lines.Count(x=>x.OrderItemId==null&&x.Payable==order.Shipping)!=1||
                orderLines.Any(l=>snapshot.Lines.Count(x=>x.OrderItemId==l.Id&&x.Payable==l.Total)!=1)||
                snapshot.Lines.Sum(x=>x.Payable)!=order.GrandTotal)
                throw Conflict("Order tender allocation does not reconcile.");
        }
        var items=await db.ReturnItems.AsNoTracking().Where(x=>x.ReturnRequestId==request.Id).ToListAsync(ct);
        if(items.Count==0||items.Any(x=>x.Status!="Inspected"||x.Quantity<=0||x.RefundAmount<0))throw Conflict("Return items must be inspected.");
        foreach(var item in items)
        {
            var original=await db.OrderItems.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==item.OrderItemId&&x.OrderId==request.OrderId,ct)??throw Conflict("Invalid return item.");
            if(original.Quantity<=0||item.Quantity>original.Quantity)throw Conflict("Invalid return quantity.");
            var max=source is not null?original.Total:order.CouponCode is null&&order.BundleSnapshot is null?decimal.Round(original.Total*item.Quantity/original.Quantity,2,MidpointRounding.ToZero):CheckoutDiscountRules.MaximumSlice(original.Total,original.Quantity,item.Quantity);
            if(source is not null)
            {
                var originalTender=source.Lines.Single(x=>x.OrderItemId==original.Id).Tender;
                var split=ReadReturnSplit(item);
                var other=await db.ReturnItems.AsNoTracking().Where(x=>x.OrderItemId==original.Id&&x.Status=="Inspected"&&x.Id!=item.Id).ToListAsync(ct);
                var splits=other.Select(ReadReturnSplit).Append(split).ToArray();
                var limits=originalTender.Amounts();
                for(var k=0;k<4;k++)
                    if(splits.Sum(x=>x.Amounts()[k])>limits[k])throw Conflict("Return exceeds original tender allocation.");
                var sourceLine=source.Lines.Single(x=>x.OrderItemId==original.Id);
                if(sourceLine.Units is not null)
                {
                    if(!Enumerable.Range(0,original.Quantity-item.Quantity+1).Any(offset=>RewardAllocationRules.Slice(sourceLine,original.Quantity,offset,item.Quantity)==split))
                        throw Conflict("Return does not match original unit tender allocation.");
                }
                else
                {
                    var upper=originalTender.Amounts().Select(v=>CheckoutDiscountRules.MaximumSlice(v,original.Quantity,item.Quantity)).ToArray();
                    if(split.Amounts().Where((v,k)=>v>upper[k]).Any())throw Conflict("Return exceeds quantity tender allocation.");
                }
            }
            var inspectedValue=await db.ReturnItems.AsNoTracking().Where(x=>x.OrderItemId==original.Id&&x.Status=="Inspected").SumAsync(x=>x.RefundAmount,ct);
            if(inspectedValue>original.Total||item.RefundAmount>max)throw Conflict("Return exceeds original line value.");
            var prior=await (from ri in db.ReturnItems join rr in db.ReturnRequests on ri.ReturnRequestId equals rr.Id
                              where ri.OrderItemId==original.Id&&rr.Id!=request.Id&&rr.Status!="Rejected"&&rr.Status!="Cancelled"&&ri.Status!="Rejected"
                              select (long)ri.Quantity).SumAsync(ct);
            if(prior+item.Quantity>original.Quantity)throw Conflict("Return quantity exceeds purchased quantity.");
        }
        var amount=items.Sum(x=>x.RefundAmount);_=RefundMinor(amount);return amount;
    }
    public async Task<RazorpayRefundDto> Create(Guid returnId,Guid actor,decimal expectedAmount,CancellationToken ct)
    {
        if(!options.Value.Enabled)throw new GatewayConfigurationException("Refund submission is disabled.",503);
        Refund refund;Payment payment;Intent intent;RazorpayCredentials keys;decimal priorSucceeded;
        await using(var tx=await db.Database.BeginTransactionAsync(ct))
        {
            await Locks(ct);
            var request=await db.ReturnRequests.SingleOrDefaultAsync(x=>x.Id==returnId,ct)??throw Missing();
            var existing=await db.Refunds.Where(x=>x.ReturnRequestId==returnId).ToListAsync(ct);
            if(existing.Count>0)
            {
                if(existing.Count!=1||existing[0].Method is not (Provider or "StoreCredits")||existing[0].PaymentId is null)throw Conflict("Return has an existing refund requiring review.");
                await tx.CommitAsync(ct);return RefundDto(existing[0]);
            }
            var amount=await EligibleAmount(request,ct);
            if(amount!=expectedAmount)throw Conflict("Refund amount changed. Refresh and approve the current amount.");
            var settledOrder=await LoadOrder(request.OrderId,null,ct);
            if(settledOrder.GrandTotal==0)
            {
                var source=await RewardLifecycle.Verify(db,settledOrder,options.Value.Mode,ct);
                var paid=await db.Payments.SingleOrDefaultAsync(x=>x.OrderId==settledOrder.Id&&x.Gateway=="StoreCredits"&&x.Method=="StoreCredits"&&x.Status!="Refunded"&&x.PaidAt!=null&&x.Amount==settledOrder.Wallet+settledOrder.GiftCardAmount,ct)??throw Conflict("Internal settlement not found.");
                if(!await db.PaymentTransactions.AnyAsync(t=>t.PaymentId==paid.Id&&t.Type=="StoreCreditsCaptured"&&t.Amount==paid.Amount&&t.Status=="Paid"&&t.GatewayReference==paid.TransactionId,ct))
                    throw Conflict("Internal payment proof missing.");
                var items=await db.ReturnItems.AsNoTracking().Where(x=>x.ReturnRequestId==request.Id).ToListAsync(ct);
                var lines=items.Select(x=>new TenderAllocationLine(x.OrderItemId,x.RefundAmount,ReadReturnSplit(x))).ToArray();
                var split=RewardAllocationRules.Sum(lines.Select(x=>x.Tender));
                if(split.Total!=amount||split.Gateway!=0||split.Loyalty!=0)throw Conflict("Internal refund does not reconcile.");
                var previous=await db.Refunds.Where(x=>x.PaymentId==paid.Id&&x.Status=="Succeeded").SumAsync(x=>x.Amount,ct);
                if(previous+amount>paid.Amount)throw Conflict("Refund exceeds internal settlement.");
                var local=new Refund{ReturnRequestId=request.Id,PaymentId=paid.Id,Method="StoreCredits",Amount=amount,Status="Succeeded",ApprovedBy=actor,CreatedAt=Now,RefundedAt=Now,
                    TenderAllocationJson=JsonSerializer.Serialize(new TenderAllocationSnapshot(1,lines))};
                await RewardLifecycle.Restore(db,settledOrder,source,split,"refund:"+local.Id.ToString("N"),Now,ct);
                db.Refunds.Add(local);
                db.PaymentTransactions.Add(new PaymentTransaction{PaymentId=paid.Id,Type="StoreCreditsRefunded",GatewayReference=local.Id.ToString("N"),Amount=amount,Status="Succeeded",CreatedAt=Now});
                paid.Status=settledOrder.PaymentStatus=previous+amount==paid.Amount?"Refunded":"PartiallyRefunded";paid.UpdatedAt=settledOrder.UpdatedAt=Now;
                if(source.Mode=="Live")Elvorysa.Persistence.Settings.EmailOutboxWriter.Order(db,"REFUND_CONFIRMED",settledOrder,local.Id.ToString("N"),Now,("Amount",Elvorysa.Persistence.Settings.EmailOutboxWriter.Money(amount)));
                await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return RefundDto(local);
            }
            payment=await db.Payments.SingleOrDefaultAsync(x=>x.OrderId==request.OrderId&&x.Gateway==Provider&&(x.Status=="Paid"||x.Status=="PartiallyRefunded"),ct)??throw Conflict("Captured Razorpay payment required.");
            if(payment.TransactionId is null||payment.GatewayOrderId is null)throw Conflict("Gateway payment reference required.");
            if(await db.Refunds.AnyAsync(x=>x.PaymentId==payment.Id&&x.Status=="Processing",ct))throw Conflict("Resolve existing in-flight refund first.");
            var order=await LoadOrder(request.OrderId,null,ct);
            var refundItems=await db.ReturnItems.AsNoTracking().Where(x=>x.ReturnRequestId==request.Id).OrderBy(x=>x.Id).ToListAsync(ct);
            var refundLines=refundItems.Select(x=>new TenderAllocationLine(x.OrderItemId,x.RefundAmount,RewardLifecycle.Mixed(order)?ReadReturnSplit(x):new(x.RefundAmount,0,0,0))).ToArray();
            var gatewayAmount=refundLines.Sum(x=>x.Tender.Gateway);
            _=RefundMinor(gatewayAmount);
            var reserved=await db.Refunds.Where(x=>x.PaymentId==payment.Id&&x.Status!="Rejected"&&x.Status!="Failed").SumAsync(x=>x.Amount,ct);
            if(reserved+gatewayAmount>payment.Amount)throw Conflict("Refund exceeds remaining payment amount.");
            priorSucceeded=await db.Refunds.Where(x=>x.PaymentId==payment.Id&&x.Status=="Succeeded").SumAsync(x=>x.Amount,ct);
            intent=await ReadIntent(payment.Id,ct);keys=await ReadCredentials(intent,ct);
            // Persist the intent BEFORE provider POST, with stable receipt/idempotency key.
            refund=new Refund{ReturnRequestId=request.Id,PaymentId=payment.Id,Method=Provider,Amount=gatewayAmount,Status="Processing",ApprovedBy=actor,CreatedAt=Now};
            // Freeze approved return line values before submitting the provider intent.
            refund.TenderAllocationJson=System.Text.Json.JsonSerializer.Serialize(new Elvorysa.Application.Rewards.TenderAllocationSnapshot(1,refundLines));
            db.Refunds.Add(refund);db.PaymentTransactions.Add(new PaymentTransaction{PaymentId=payment.Id,Type="RazorpayRefundIntent",GatewayReference=refund.Id.ToString("N"),Amount=gatewayAmount,Status="Processing",CreatedAt=Now});
            await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        }
        db.ChangeTracker.Clear();
        var remotePayment=await gateway.GetPaymentAsync(keys,payment.TransactionId!,ct);
        if(remotePayment.Id!=payment.TransactionId||remotePayment.OrderId!=payment.GatewayOrderId||remotePayment.Amount!=RazorpayPaymentRules.ToMinor(payment.Amount)||remotePayment.Currency!="INR"||!remotePayment.Captured||remotePayment.AmountRefunded!=checked((long)(priorSucceeded*100m))||remotePayment.AmountRefunded+RefundMinor(refund.Amount)>remotePayment.Amount)
            throw Conflict("Gateway refund balance does not match local records. Review in dashboard.");
        var remote=await gateway.CreateRefundAsync(keys,payment.TransactionId!,RefundMinor(refund.Amount),refund.Id.ToString("N"),ct);
        return await ApplyRefund(refund.Id,remote,ct);
    }
    public async Task<RazorpayRefundDto> Recover(Guid refundId,string gatewayRefundId,CancellationToken ct)
    {
        var r=await db.Refunds.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==refundId&&x.Method==Provider&&x.PaymentId!=null,ct)??throw Missing();
        var p=await db.Payments.AsNoTracking().SingleAsync(x=>x.Id==r.PaymentId&&x.Gateway==Provider,ct);
        var keys=await ReadCredentials(await ReadIntent(p.Id,ct),ct);
        var remote=await gateway.GetRefundAsync(keys,p.TransactionId??throw Conflict("Missing payment reference."),gatewayRefundId,ct);
        if(remote.Id!=gatewayRefundId)throw Conflict("Gateway refund reference differs.");
        return await ApplyRefund(r.Id,remote,ct);
    }
    private async Task<RazorpayRefundDto> ApplyRefund(Guid refundId,GatewayRefund remote,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);await Locks(ct);
        var r=await db.Refunds.SingleOrDefaultAsync(x=>x.Id==refundId&&x.Method==Provider&&x.PaymentId!=null,ct)??throw Missing();
        var p=await db.Payments.SingleAsync(x=>x.Id==r.PaymentId&&x.Gateway==Provider,ct);
        var intent=await ReadIntent(p.Id,ct);
        if(!RazorpayPaymentRules.ValidId(remote.Id,"rfnd_")||remote.PaymentId!=p.TransactionId||remote.Amount!=RefundMinor(r.Amount)||remote.Currency!="INR"||remote.Receipt!=r.Id.ToString("N")||(r.GatewayRefundId is not null&&r.GatewayRefundId!=remote.Id))
            throw Conflict("Provider refund does not match the approved local refund.");
        if(await db.Refunds.AnyAsync(x=>x.Id!=r.Id&&x.PaymentId==p.Id&&x.GatewayRefundId==remote.Id,ct))throw Conflict("Refund already linked.");
        var status=remote.Status switch{"processed"=>"Succeeded","pending"=>"Processing","failed"=>"Failed",_=>throw Conflict("Unknown provider refund status.")};
        if(r.Status=="Succeeded"&&status!="Succeeded")throw Conflict("Cannot regress successful refund.");
        if(r.Status is not ("Processing" or "Succeeded" or "Failed"))throw Conflict("Refund has no approved submission intent.");
        var newlySucceeded=r.Status!="Succeeded"&&status=="Succeeded";
        r.GatewayRefundId=remote.Id;r.Status=status;r.UpdatedAt=Now;
        if(status=="Succeeded")
        {
            var previous=await db.Refunds.Where(x=>x.PaymentId==p.Id&&x.Id!=r.Id&&x.Status=="Succeeded").SumAsync(x=>x.Amount,ct);
            var total=previous+r.Amount;if(total>p.Amount)throw Conflict("Refund balance exceeds payment.");
            r.RefundedAt??=Now;
            p.Status=total==p.Amount?"Refunded":"PartiallyRefunded";p.UpdatedAt=Now;
            var order=await LoadOrder(p.OrderId,null,ct);order.PaymentStatus=p.Status;order.UpdatedAt=Now;
            if(newlySucceeded&&RewardLifecycle.Mixed(order))
            {
                var source=await RewardLifecycle.Verify(db,order,intent.Mode.ToString(),ct);
                var plan=ReadRefundPlan(r);
                var approved=await db.ReturnItems.AsNoTracking().Where(x=>x.ReturnRequestId==r.ReturnRequestId).ToListAsync(ct);
                if(plan.Lines.Length!=approved.Count||approved.Any(x=>plan.Lines.Count(l=>l.OrderItemId==x.OrderItemId&&l.Tender==ReadReturnSplit(x))!=1))
                    throw Conflict("Saved refund plan differs from inspected return.");
                var tender=new RewardTender(r.Amount,plan.Lines.Sum(x=>x.Tender.Wallet),plan.Lines.Sum(x=>x.Tender.Loyalty),plan.Lines.Sum(x=>x.Tender.GiftCard));
                await RewardLifecycle.Restore(db,order,source,tender,"refund:"+r.Id.ToString("N"),Now,ct);
            }
            if(newlySucceeded&&intent.Mode==PaymentGatewayMode.Live)await LoyaltyEarning.ReverseRefund(db,order,r.Id,r.Amount,clock,ct);
            if(newlySucceeded&&intent.Mode==PaymentGatewayMode.Live)Elvorysa.Persistence.Settings.EmailOutboxWriter.Order(db,"REFUND_CONFIRMED",order,r.Id.ToString("N"),Now,("Amount",Elvorysa.Persistence.Settings.EmailOutboxWriter.Money(TotalRefund(r))));
            // Return completion/restocking is a separate inspected physical goods operation.
        }
        var type=status=="Succeeded"?"RazorpayRefundProcessed":status=="Failed"?"RazorpayRefundFailed":"RazorpayRefundPending";
        if(!await db.PaymentTransactions.AnyAsync(x=>x.PaymentId==p.Id&&x.Type==type&&x.GatewayReference==remote.Id,ct))
            db.PaymentTransactions.Add(new PaymentTransaction{PaymentId=p.Id,Type=type,GatewayReference=remote.Id,Amount=r.Amount,Status=status,CreatedAt=Now});
        var mode=intent.Mode.ToString();var events=await db.PaymentWebhookEvents.Where(x=>x.Provider==Provider&&x.Mode==mode&&x.Status=="Pending"&&x.GatewayRefundId==remote.Id&&x.GatewayPaymentId==remote.PaymentId).ToListAsync(ct);
        foreach(var e in events){if(e.EventType=="refund.created"||e.EventType=="refund.processed"&&status=="Succeeded"||e.EventType=="refund.failed"&&status=="Failed"){e.Status="Processed";e.ProcessedAt=Now;}}
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return RefundDto(r);
    }
    public async Task ReconcileEvent(Guid eventId,CancellationToken ct)
    {
        var e=await db.PaymentWebhookEvents.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==eventId&&x.Status=="Pending",ct);
        if(e is null||e.Provider!=Provider||e.Mode!=options.Value.Mode||e.GatewayPaymentId is null||e.GatewayRefundId is null)return;
        var p=await db.Payments.AsNoTracking().SingleOrDefaultAsync(x=>x.Gateway==Provider&&x.TransactionId==e.GatewayPaymentId,ct);
        if(p is null)return;
        var keys=await ReadCredentials(await ReadIntent(p.Id,ct),ct);
        var remote=await gateway.GetRefundAsync(keys,e.GatewayPaymentId,e.GatewayRefundId,ct);
        if(remote.Id!=e.GatewayRefundId||!Guid.TryParseExact(remote.Receipt,"N",out var refundId))return;
        if(!await db.Refunds.AnyAsync(x=>x.Id==refundId&&x.PaymentId==p.Id&&x.Method==Provider,ct))return;
        await ApplyRefund(refundId,remote,ct);
    }
    public async Task<PageResult<RefundEligibleReturn>> Eligible(int page,CancellationToken ct)
    {
        if(page is <1 or >10000)throw new GatewayConfigurationException("Invalid page.");
        var q=from r in db.ReturnRequests.AsNoTracking() join o in db.Orders.AsNoTracking() on r.OrderId equals o.Id where r.Status=="Inspected"&&r.ApprovedBy!=null&&r.ApprovedAt!=null select new {r.Id,r.ReturnNumber,o.OrderNumber,r.CreatedAt};
        var rows=await q.OrderByDescending(x=>x.CreatedAt).ThenByDescending(x=>x.Id).Skip((page-1)*24).Take(24).ToListAsync(ct);
        var list=new List<RefundEligibleReturn>();
        foreach(var row in rows)
        {
            var amount=await db.ReturnItems.Where(x=>x.ReturnRequestId==row.Id).SumAsync(x=>x.RefundAmount,ct);
            var refund=await db.Refunds.AsNoTracking().Where(x=>x.ReturnRequestId==row.Id).OrderByDescending(x=>x.CreatedAt).FirstOrDefaultAsync(ct);
            list.Add(new(row.Id,row.ReturnNumber,row.OrderNumber,amount,refund?.Id,refund?.Status));
        }
        return new(list,await q.CountAsync(ct),page,24);
    }
}
