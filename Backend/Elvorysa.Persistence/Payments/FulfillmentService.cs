using Elvorysa.Application.Inventory;
using Elvorysa.Application.Rewards;
using Elvorysa.Persistence.Rewards;
using System.Text.Json;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Elvorysa.Domain.Orders;
using Elvorysa.Domain.Fulfillment;
using Elvorysa.Domain.Returns;
using Elvorysa.Persistence.Inventory;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence.Payments;

// Single complete shipment and one order line per return request.
public sealed class FulfillmentService(ElvorysaDbContext db,IOrderStockService stock,TimeProvider clock,Microsoft.Extensions.Options.IOptions<RewardsEngineOptions>? rewards=null,Microsoft.Extensions.Options.IOptions<Elvorysa.Application.Finance.GstInvoiceOptions>? invoices=null):IFulfillmentService
{
    private DateTimeOffset Now=>clock.GetUtcNow();
    private static GatewayConfigurationException Error(string message,int status=409)=>new(message,status);
    private async Task<Order> Order(Guid id,CancellationToken ct)=>await db.Orders.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Error("Order not found.",404);
    private static void Page(int page){if(page is <1 or >10000)throw Error("Invalid page.",400);}
    private static string Required(string? value,int max)
    {value=value?.Trim();if(string.IsNullOrWhiteSpace(value)||value.Length>max||value.Any(char.IsControl))throw Error("Required field is missing or invalid.",400);return value;}
    private async Task<FulfillmentOrderDto> Summary(Order o,CancellationToken ct)
    {
        var shipment=await db.Shipments.AsNoTracking().Where(x=>x.OrderId==o.Id).OrderByDescending(x=>x.CreatedAt).FirstOrDefaultAsync(ct);
        return new(o.Id,o.OrderNumber,o.OrderStatus,o.PaymentStatus,o.GrandTotal,shipment?.Courier,shipment?.TrackingNumber,o.CreatedAt);
    }
    private void History(Order o,string status,Guid? actor,string remarks)
    {
        db.OrderStatusHistory.Add(new OrderStatusHistory{OrderId=o.Id,PreviousStatus=o.OrderStatus,NewStatus=status,ChangedBy=actor,Remarks=remarks,CreatedAt=Now});
        o.OrderStatus=status;o.UpdatedAt=Now;
    }
    // Use existing committed lifecycle records, avoiding duplicate event writes.
    public async Task<IReadOnlyList<StaffOrderNotificationDto>> Notifications(CancellationToken ct)
    {
        const int limit=50;
        var history=await (from h in db.OrderStatusHistory.AsNoTracking()
                           join o in db.Orders.AsNoTracking() on h.OrderId equals o.Id
                           orderby h.CreatedAt descending,h.Id descending
                           select new {h.Id,h.OrderId,o.OrderNumber,h.PreviousStatus,h.NewStatus,h.Remarks,h.CreatedAt})
                           .Take(limit).ToListAsync(ct);
        var returns=await (from r in db.ReturnRequests.AsNoTracking()
                           join o in db.Orders.AsNoTracking() on r.OrderId equals o.Id
                           orderby r.RequestedAt descending,r.Id descending
                           select new StaffOrderNotificationDto(r.Id,"return",o.Id,o.OrderNumber,"Return requested",r.RequestedAt))
                           .Take(limit).ToListAsync(ct);
        var paid=await (from p in db.Payments.AsNoTracking()
                        join o in db.Orders.AsNoTracking() on p.OrderId equals o.Id
                        where p.PaidAt!=null
                        orderby p.PaidAt descending,p.Id descending
                        select new StaffOrderNotificationDto(p.Id,"payment",o.Id,o.OrderNumber,"Payment received",p.PaidAt!.Value))
                        .Take(limit).ToListAsync(ct);
        var failed=await (from t in db.PaymentTransactions.AsNoTracking()
                          join p in db.Payments.AsNoTracking() on t.PaymentId equals p.Id
                          join o in db.Orders.AsNoTracking() on p.OrderId equals o.Id
                          where t.Type=="RazorpayAttemptFailed"
                          orderby t.CreatedAt descending,t.Id descending
                          select new StaffOrderNotificationDto(t.Id,"payment-failed",o.Id,o.OrderNumber,"Payment attempt failed",t.CreatedAt))
                          .Take(limit).ToListAsync(ct);
        var refunds=await (from r in db.Refunds.AsNoTracking()
                           join rr in db.ReturnRequests.AsNoTracking() on r.ReturnRequestId equals rr.Id
                           join o in db.Orders.AsNoTracking() on rr.OrderId equals o.Id
                           where r.RefundedAt!=null
                           orderby r.RefundedAt descending,r.Id descending
                           select new StaffOrderNotificationDto(r.Id,"refund",o.Id,o.OrderNumber,"Refund completed",r.RefundedAt!.Value))
                           .Take(limit).ToListAsync(ct);
        var events=history.Select(h=>new StaffOrderNotificationDto(h.Id,"order",h.OrderId,h.OrderNumber,
            h.Remarks?.StartsWith("Cancellation requested",StringComparison.OrdinalIgnoreCase)==true ? "Cancellation requested" :
            h.Remarks?.StartsWith("Customer withdrew cancellation",StringComparison.OrdinalIgnoreCase)==true ? "Cancellation withdrawn" :
            h.PreviousStatus=="Pending"&&h.NewStatus=="Confirmed" ? "New order received" :
            h.NewStatus=="Cancelled" ? "Order cancelled" : "Order status: "+h.NewStatus,h.CreatedAt));
        return events.Concat(returns).Concat(paid).Concat(failed).Concat(refunds).OrderByDescending(x=>x.At).ThenByDescending(x=>x.Id).Take(limit).ToArray();
    }
    public async Task<PageResult<FulfillmentOrderDto>> Orders(int page,CancellationToken ct,Guid? orderId=null)
    {
        Page(page);var q=db.Orders.AsNoTracking();if(orderId.HasValue)q=q.Where(x=>x.Id==orderId.Value);var rows=await q.OrderByDescending(x=>x.CreatedAt).ThenByDescending(x=>x.Id).Skip((page-1)*24).Take(24).ToListAsync(ct);
        var items=new List<FulfillmentOrderDto>();foreach(var o in rows)items.Add(await Summary(o,ct));return new(items,await q.CountAsync(ct),page,24);
    }
    public async Task<StaffOrderDetailDto> OrderDetails(Guid id,CancellationToken ct)
    {
        var order=await db.Orders.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Error("Order not found.",404);
        var model=await OrderReadModel.Read(db,order,ct);
        var history=await db.OrderStatusHistory.AsNoTracking().Where(x=>x.OrderId==id).OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id)
            .Select(x=>new StaffOrderHistoryDto(x.PreviousStatus,x.NewStatus,x.Remarks,x.CreatedAt)).Take(100).ToArrayAsync(ct);
        var requests=await db.ReturnRequests.AsNoTracking().Where(x=>x.OrderId==id).OrderByDescending(x=>x.RequestedAt).ToListAsync(ct);
        var returns=new List<ReturnRecordDto>();
        foreach(var request in requests)returns.Add(await ReturnDto(request,ct));
        return new(model,returns.ToArray(),history);
    }
    public async Task<ReturnRecordDto> ReturnDetails(Guid id,CancellationToken ct)
    {
        var request=await db.ReturnRequests.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Error("Return not found.",404);
        return await ReturnDto(request,ct);
    }
    public async Task<FulfillmentOrderDto> Transition(Guid orderId,Guid actor,FulfillmentTransitionRequest request,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);await StockWriteLock.AcquireAsync(db,ct);
        var o=await Order(orderId,ct);
        if(o.OrderStatus==request.Status){var saved=await Summary(o,ct);await tx.CommitAsync(ct);return saved;}
        if(o.PaymentStatus!="Paid")throw Error("Only fully paid orders can be fulfilled.");
        if(o.CancellationRequestedAt.HasValue)throw Error("Customer cancellation request requires resolution before fulfillment.");
        var allowed=(o.OrderStatus,request.Status) is ("Confirmed","Processing") or ("Processing","Packed") or ("Packed","Shipped") or ("Shipped","OutForDelivery") or ("OutForDelivery","Delivered") or ("Shipped","Delivered");
        if(!allowed)throw Error("Invalid order status transition.");
        if(request.Status=="Shipped")
        {
            if(invoices?.Value is {Enabled:true,AutomaticIssuanceEnabled:true,AutomaticIssuanceAfterUtc:{} cutoff}
                &&await Elvorysa.Persistence.Finance.GstInvoiceService.LivePaidOrders(db,cutoff).AnyAsync(id=>id==o.Id,ct)
                &&!await db.Invoices.AnyAsync(i=>i.OrderId==o.Id,ct))
                throw Error("GST invoice is pending. Issue or reconcile the invoice before dispatch.");
            var courier=Required(request.Courier,100);var tracking=Required(request.TrackingNumber,120);
            if(await db.Shipments.AnyAsync(x=>x.OrderId==o.Id,ct))throw Error("Order already has a shipment.");
            if(await db.Shipments.AnyAsync(x=>x.Courier==courier&&x.Awb==tracking,ct))throw Error("Tracking number already assigned.");
            var items=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==o.Id).ToListAsync(ct);
            if(items.Count==0)throw Error("Order has no items.");
            var shipment=new Shipment{OrderId=o.Id,Courier=courier,TrackingNumber=tracking,Awb=tracking,Status="Shipped",ShippedAt=Now,CreatedAt=Now};
            // Distinct event IDs; transaction and state machine provide retry safety.
            foreach(var item in items)await stock.DispatchAsync(item.Id,item.Quantity,Guid.NewGuid(),actor,ct);
            db.Shipments.Add(shipment);
            foreach(var item in items)db.ShipmentItems.Add(new ShipmentItem{ShipmentId=shipment.Id,OrderItemId=item.Id,Quantity=item.Quantity,CreatedAt=Now});
            db.ShipmentTrackingHistory.Add(new ShipmentTrackingHistory{ShipmentId=shipment.Id,Status="Shipped",EventAt=Now,CreatedAt=Now});
        }
        if(request.Status is "OutForDelivery" or "Delivered")
        {
            var shipment=await db.Shipments.SingleOrDefaultAsync(x=>x.OrderId==o.Id,ct)??throw Error("Shipment not found.");
            shipment.Status=request.Status;shipment.UpdatedAt=Now;if(request.Status=="Delivered")shipment.DeliveredAt=Now;
            db.ShipmentTrackingHistory.Add(new ShipmentTrackingHistory{ShipmentId=shipment.Id,Status=request.Status,EventAt=Now,CreatedAt=Now});
        }
        History(o,request.Status,actor,"Staff fulfillment transition.");
        if(request.Status=="Shipped")Elvorysa.Persistence.Settings.EmailOutboxWriter.Order(db,"ORDER_SHIPPED",o,o.Id.ToString("N"),Now,("TrackingNumber",request.TrackingNumber!));
        if(request.Status=="Delivered")await LoyaltyEarning.EarnDelivered(db,o,rewards?.Value,clock,ct);
        if(request.Status=="Delivered")Elvorysa.Persistence.Settings.EmailOutboxWriter.Order(db,"ORDER_DELIVERED",o,o.Id.ToString("N"),Now);
        await db.SaveChangesAsync(ct);var result=await Summary(o,ct);await tx.CommitAsync(ct);return result;
    }
    private Task<long> ReservedReturns(Guid line,CancellationToken ct)=>(from ri in db.ReturnItems join rr in db.ReturnRequests on ri.ReturnRequestId equals rr.Id where ri.OrderItemId==line&&rr.Status!="Cancelled"&&rr.Status!="Rejected"&&ri.Status!="Rejected" select (long)ri.Quantity).SumAsync(ct);
    private static bool ReturnAllowed(Order o)=>o.OrderStatus is ("Delivered" or "PartiallyReturned")&&o.PaymentStatus is ("Paid" or "PartiallyRefunded")&&(!RewardLifecycle.Mixed(o)||o.TenderAllocationJson!=null)&&(o.BundleSnapshot!=null&&o.CouponCode is null||o.BundleSnapshot==null&&(o.Discount==0&&o.CouponCode is null||o.Discount>0&&o.CouponCode is not null));
    private Task<DateTimeOffset?> DeliveredAt(Guid orderId,CancellationToken ct)=>
        db.Shipments.AsNoTracking().Where(x=>x.OrderId==orderId&&x.DeliveredAt!=null).MaxAsync(x=>x.DeliveredAt,ct);

    private bool WithinReturnWindow(int? days,DateTimeOffset? delivered)
    {
        if(days is null)return true;
        if(days is <1 or >365)return false;
        return delivered.HasValue&&Now<=delivered.Value.AddDays(days.Value);
    }
    public async Task<IReadOnlyList<ReturnableItemDto>> Returnable(Guid actor,Guid orderId,CancellationToken ct)
    {
        var o=await db.Orders.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==orderId&&x.UserId==actor,ct)??throw Error("Order not found.",404);
        if(!ReturnAllowed(o))return [];
        var delivered=await DeliveredAt(o.Id,ct);
        if(!WithinReturnWindow(o.ReturnWindowDays,delivered))return [];
        var items=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==o.Id).ToListAsync(ct);var result=new List<ReturnableItemDto>();
        var ids=items.Select(x=>x.Id).ToArray();
        var reserved=await (from i in db.ReturnItems.AsNoTracking() join r in db.ReturnRequests.AsNoTracking() on i.ReturnRequestId equals r.Id where ids.Contains(i.OrderItemId)&&r.Status!="Rejected"&&r.Status!="Cancelled"&&i.Status!="Rejected" group i by i.OrderItemId into g select new{Id=g.Key,Qty=g.Sum(x=>(long)x.Quantity)}).ToDictionaryAsync(x=>x.Id,x=>x.Qty,ct);
        foreach(var x in items){if(!WithinReturnWindow(x.ReturnWindowDaysSnapshot,delivered))continue;var remaining=Math.Max(0,x.Quantity-reserved.GetValueOrDefault(x.Id));if(remaining>0)result.Add(new(x.Id,x.ProductName,x.Sku,x.Quantity,(int)remaining));}
        return result;
    }
    private async Task<ReturnRecordDto> ReturnDto(ReturnRequest r,CancellationToken ct)
    {
        var o=await db.Orders.AsNoTracking().SingleAsync(x=>x.Id==r.OrderId,ct);
        var line=await db.ReturnItems.AsNoTracking().SingleAsync(x=>x.ReturnRequestId==r.Id,ct);
        var item=await db.OrderItems.AsNoTracking().SingleAsync(x=>x.Id==line.OrderItemId,ct);
        var product=await db.ProductVariants.AsNoTracking().Where(v=>v.Id==item.ProductVariantId&&v.Product.Status==Elvorysa.Domain.Catalog.ProductStatus.Active&&v.Product.Brand.IsActive).Select(v=>v.Product.Slug).FirstOrDefaultAsync(ct);
        var image=await db.ProductImages.AsNoTracking().Where(i=>i.ProductVariantId==item.ProductVariantId||
            (i.ProductVariantId==null&&db.ProductVariants.Any(v=>v.Id==item.ProductVariantId&&v.ProductId==i.ProductId)))
            .OrderByDescending(i=>i.ProductVariantId==item.ProductVariantId).ThenByDescending(i=>i.IsPrimary).ThenBy(i=>i.DisplayOrder).ThenBy(i=>i.Id).Select(i=>i.ImageUrl).FirstOrDefaultAsync(ct);
        return new(r.Id,r.ReturnNumber,o.OrderNumber,item.ProductName,item.Sku,line.Quantity,r.Reason,r.Status,line.RefundAmount,line.Restock,line.Condition,o.Id,product,image,r.RequestedAt);
    }
    public async Task<ReturnRecordDto> RequestReturn(Guid actor,RequestReturnInput request,CancellationToken ct)
    {
        if(request.RequestId==Guid.Empty||request.Quantity<=0)throw Error("Invalid request.",400);
        var reason=Required(request.Reason,200);
        await using var tx=await db.Database.BeginTransactionAsync(ct);await StockWriteLock.AcquireAsync(db,ct);
        var existing=await db.ReturnRequests.SingleOrDefaultAsync(x=>x.Id==request.RequestId,ct);
        if(existing is not null){if(existing.UserId!=actor)throw Error("Return not found.",404);var saved=await ReturnDto(existing,ct);await tx.CommitAsync(ct);return saved;}
        var o=await db.Orders.SingleOrDefaultAsync(x=>x.Id==request.OrderId&&x.UserId==actor,ct)??throw Error("Order not found.",404);
        var delivered=await DeliveredAt(o.Id,ct);
        if(!ReturnAllowed(o)||!WithinReturnWindow(o.ReturnWindowDays,delivered))throw Error("Order not eligible for return or return period expired.");
        var item=await db.OrderItems.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==request.OrderItemId&&x.OrderId==o.Id,ct)??throw Error("Order item not found.",404);
        if(!WithinReturnWindow(item.ReturnWindowDaysSnapshot,delivered))throw Error("Product return period expired or standard returns are unavailable. Contact support for an exceptional return.");
        if(request.Quantity+await ReservedReturns(item.Id,ct)>item.Quantity)throw Error("Return exceeds remaining purchased quantity.");
        var r=new ReturnRequest{Id=request.RequestId,ReturnNumber="RT-"+request.RequestId.ToString("N"),OrderId=o.Id,UserId=actor,Reason=reason,CreatedAt=Now,RequestedAt=Now};
        db.ReturnRequests.Add(r);
        Elvorysa.Persistence.Settings.EmailOutboxWriter.Order(db,"RETURN_UPDATED",o,r.Id.ToString("N")+":Requested",Now,("ReturnNumber",r.ReturnNumber),("Status","Requested"));
        db.ReturnItems.Add(new ReturnItem{ReturnRequestId=r.Id,OrderItemId=item.Id,Quantity=request.Quantity,RefundAmount=0,CreatedAt=Now});
        await db.SaveChangesAsync(ct);var dto=await ReturnDto(r,ct);await tx.CommitAsync(ct);return dto;
    }
    public async Task<PageResult<ReturnRecordDto>> Returns(Guid? actor,int page,CancellationToken ct)
    {
        Page(page);var q=db.ReturnRequests.AsNoTracking().Where(x=>!actor.HasValue||x.UserId==actor);
        // Existing legacy multi-line returns are handled separately; do not mutate them with this single-line workflow.
        q=q.Where(x=>db.ReturnItems.Count(i=>i.ReturnRequestId==x.Id)==1);
        var rows=await q.OrderByDescending(x=>x.CreatedAt).ThenByDescending(x=>x.Id).Skip((page-1)*24).Take(24).ToListAsync(ct);
        var result=new List<ReturnRecordDto>();foreach(var r in rows)result.Add(await ReturnDto(r,ct));return new(result,await q.CountAsync(ct),page,24);
    }
    public async Task<ReturnRecordDto> TransitionReturn(Guid id,Guid actor,ReturnTransitionInput input,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);await StockWriteLock.AcquireAsync(db,ct);
        var r=await db.ReturnRequests.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Error("Return not found.",404);
        if(r.Status==input.Status){var previous=await ReturnDto(r,ct);await tx.CommitAsync(ct);return previous;}
        var lines=await db.ReturnItems.Where(x=>x.ReturnRequestId==id).ToListAsync(ct);if(lines.Count!=1)throw Error("Single-line return required.");
        var line=lines[0];var o=await Order(r.OrderId,ct);
        if(!ReturnAllowed(o))throw Error("Order no longer eligible for this return.");
        if((r.Status,input.Status) is not (("Requested","Approved") or ("Requested","Rejected") or ("Approved","Received") or ("Received","Inspected")))throw Error("Invalid return transition.");
        if(input.Status=="Approved"){r.ApprovedBy=actor;r.ApprovedAt=Now;}
        if(input.Status=="Inspected")
        {
            if(input.Condition is not ("Sellable" or "Damaged" or "Opened"))throw Error("Select inspected condition.",400);
            var original=await db.OrderItems.AsNoTracking().SingleAsync(x=>x.Id==line.OrderItemId&&x.OrderId==o.Id,ct);
            if(await ReservedReturns(original.Id,ct)>original.Quantity)throw Error("Return exceeds purchased quantity.");
            line.Condition=input.Condition;line.Restock=input.Condition=="Sellable";
            var inspected=await db.ReturnItems.AsNoTracking().Where(x=>x.OrderItemId==original.Id&&x.Id!=line.Id&&x.Status=="Inspected").SumAsync(x=>(long)x.Quantity,ct);
            if(RewardLifecycle.Mixed(o))
            {
                var snapshot=await RewardLifecycle.Verify(db,o,null,ct);
                var source=snapshot.Lines.Single(x=>x.OrderItemId==original.Id);
                var split=RewardAllocationRules.Slice(source,original.Quantity,inspected,line.Quantity);
                line.TenderAllocationJson=JsonSerializer.Serialize(split);line.RefundAmount=split.Total;
            }
            else line.RefundAmount=o.CouponCode is null&&o.BundleSnapshot is null?decimal.Round(original.Total*line.Quantity/original.Quantity,2,MidpointRounding.ToZero):CheckoutDiscountRules.RefundSlice(original.Total,original.Quantity,inspected,line.Quantity);
            if(line.RefundAmount<=0)throw Error("Zero-value return requires manual review.");
        }
        r.Status=input.Status;r.UpdatedAt=Now;line.Status=input.Status;line.UpdatedAt=Now;
        Elvorysa.Persistence.Settings.EmailOutboxWriter.Order(db,"RETURN_UPDATED",o,r.Id.ToString("N")+":"+input.Status,Now,("ReturnNumber",r.ReturnNumber),("Status",input.Status));
        await db.SaveChangesAsync(ct);
        if(input.Status=="Inspected"&&line.Restock)await stock.RestockReturnAsync(line.Id,line.Id,actor,ct);
        // Record the physical return, while refund service independently verifies financial settlement.
        if(input.Status=="Inspected"&&o.OrderStatus=="Delivered"){History(o,"PartiallyReturned",actor,"Return inspected.");await db.SaveChangesAsync(ct);}
        var result=await ReturnDto(r,ct);await tx.CommitAsync(ct);return result;
    }
    public Task<bool> CancelUnstarted(Guid orderId,CancellationToken ct)=>CancelCore(orderId,null,ct);
    public Task<bool> CancelCustomerUnstarted(Guid orderId,Guid actor,CancellationToken ct)=>CancelCore(orderId,actor,ct);
    public async Task<bool> WithdrawCancellation(Guid orderId,Guid actor,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);await StockWriteLock.AcquireAsync(db,ct);
        var o=await db.Orders.SingleOrDefaultAsync(x=>x.Id==orderId&&x.UserId==actor,ct)??throw Error("Order not found.",404);
        if(o.OrderStatus!="Confirmed")throw Error("Cancellation request cannot be withdrawn.");
        if(o.CancellationRequestedAt.HasValue)
        {
            o.CancellationRequestedAt=null;o.UpdatedAt=Now;
            db.OrderStatusHistory.Add(new OrderStatusHistory{OrderId=o.Id,PreviousStatus=o.OrderStatus,NewStatus=o.OrderStatus,ChangedBy=actor,Remarks="Customer withdrew cancellation request.",CreatedAt=Now});
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);return true;
    }
    private async Task<bool> CancelCore(Guid orderId,Guid? actor,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);await StockWriteLock.AcquireAsync(db,ct);
        var o=await db.Orders.SingleOrDefaultAsync(x=>x.Id==orderId,ct);
        if(actor.HasValue&&(o is null||o.UserId!=actor))throw Error("Order not found.",404);
        if(actor.HasValue&&o?.OrderStatus=="Cancelled"){await tx.CommitAsync(ct);return true;}
        if(actor.HasValue&&o is not null&&o.OrderStatus=="Confirmed"&&o.PaymentStatus is ("Pending" or "Authorized" or "Paid")&&await db.Payments.AnyAsync(x=>x.OrderId==orderId&&x.Gateway=="Razorpay",ct))
        {
            if(!o.CancellationRequestedAt.HasValue)
            {
                o.CancellationRequestedAt=Now;o.UpdatedAt=Now;
                db.OrderStatusHistory.Add(new OrderStatusHistory{OrderId=o.Id,PreviousStatus=o.OrderStatus,NewStatus=o.OrderStatus,ChangedBy=actor,Remarks="Cancellation requested; provider reconciliation required. Stock and credits held.",CreatedAt=Now});
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);return false;
        }
        // Never expire a provider order or an uncertain create intent. A late capture could still arrive.
        if(o is null||o.OrderNumber!="EL-"+o.Id.ToString("N")||o.OrderStatus!="Confirmed"||o.PaymentStatus!="Pending"||await db.Payments.AnyAsync(x=>x.OrderId==orderId,ct)){await tx.CommitAsync(ct);return false;}
        var items=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==o.Id).ToListAsync(ct);
        foreach(var item in items)
        {
            var reserved=await db.InventoryTransactions.Where(x=>x.ReferenceType=="OrderItem"&&x.ReferenceId==item.Id&&x.ProductVariantId==item.ProductVariantId).SumAsync(x=>(long)x.ReservedQuantityChange,ct);
            if(reserved>0)await stock.ReleaseAsync(item.Id,checked((int)reserved),Guid.NewGuid(),null,ct);
        }
        if(RewardLifecycle.Mixed(o))
        {
            var source=await RewardLifecycle.Verify(db,o,null,ct);
            await RewardLifecycle.Restore(db,o,source,new(0,o.Wallet,o.Loyalty,o.GiftCardAmount),"release:"+o.Id.ToString("N"),Now,ct);
        }
        History(o,"Cancelled",actor,actor.HasValue?"Customer cancelled before payment initiation.":"Unpaid reservation expired before payment initiation.");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return true;
    }
}
