using Elvorysa.Persistence.Rewards;
using Elvorysa.Application.Rewards;
using Elvorysa.Contracts;
using Elvorysa.Domain.Catalog;
using Elvorysa.Domain.Orders;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence.Payments;

// Historical names, SKU, amounts and tax remain order snapshots. Current catalog
// metadata is optional display-only data and must not affect historical totals.
internal static class OrderReadModel
{
    public static async Task<CheckoutOrderDto> Read(ElvorysaDbContext db,Order order,CancellationToken ct,bool details=true)
    {
        var lines=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==order.Id).OrderBy(x=>x.Id)
            .Select(x=>new CheckoutQuoteLine(x.ProductVariantId,x.ProductName,x.Sku,x.Quantity,x.UnitPrice,x.TaxRate,x.TaxAmount,x.Total,x.Discount,
                db.ProductVariants.Where(v=>v.Id==x.ProductVariantId&&v.Product.Status==ProductStatus.Active&&v.Product.Brand.IsActive)
                    .Select(v=>v.Product.Slug).FirstOrDefault(),
                db.ProductImages.Where(i=>i.ProductVariantId==x.ProductVariantId||
                    (i.ProductVariantId==null&&db.ProductVariants.Any(v=>v.Id==x.ProductVariantId&&v.ProductId==i.ProductId)))
                    .OrderByDescending(i=>i.ProductVariantId==x.ProductVariantId).ThenByDescending(i=>i.IsPrimary).ThenBy(i=>i.DisplayOrder).ThenBy(i=>i.Id)
                    .Select(i=>i.ImageUrl).FirstOrDefault(),x.Id)).ToListAsync(ct);
        CheckoutAddress? address=null;
        Elvorysa.Domain.Fulfillment.Shipment? shipment=null;
        if(details)
        {
            address=await db.OrderAddresses.AsNoTracking().Where(x=>x.OrderId==order.Id&&x.Type=="Shipping")
                .OrderBy(x=>x.Id).Select(x=>new CheckoutAddress(x.FullName,x.Mobile,x.AddressLine1,x.AddressLine2,x.City,x.State,x.PostalCode)).FirstOrDefaultAsync(ct);
            shipment=await db.Shipments.AsNoTracking().Where(x=>x.OrderId==order.Id).OrderByDescending(x=>x.CreatedAt).FirstOrDefaultAsync(ct);
        }
        return new(order.Id,order.OrderNumber,order.OrderStatus,order.PaymentStatus,order.GrandTotal,lines,order.Subtotal,order.Tax,order.Shipping,order.CreatedAt,order.Discount,order.CouponCode,order.BundleSnapshot is null?null:System.Text.Json.JsonSerializer.Deserialize<BundleCheckoutSnapshot>(order.BundleSnapshot),order.Wallet,order.GiftCardAmount,order.Loyalty>0?System.Text.Json.JsonSerializer.Deserialize<TenderAllocationSnapshot>(order.TenderAllocationJson!)?.LoyaltyLots?.Sum(x=>x.Points)??0:0,order.Loyalty,order.CancellationRequestedAt,address,shipment?.Courier,shipment?.TrackingNumber,shipment?.ShippedAt,shipment?.DeliveredAt);
    }
}
