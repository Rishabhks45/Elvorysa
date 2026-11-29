using Elvorysa.Application.Inventory;
using Elvorysa.Application.Rewards;
using Elvorysa.Persistence.Rewards;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Elvorysa.Domain.Catalog;
using Elvorysa.Domain.Orders;
using Elvorysa.Persistence.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Elvorysa.Persistence.Payments;

// Direct checkout for authenticated customers. No invented tax/shipping rate.
public sealed class CheckoutService(ElvorysaDbContext db,IOrderStockService stock,IRazorpayCredentialReader credentials,IOptions<RazorpayCheckoutOptions> options,TimeProvider clock,Elvorysa.Application.Settings.IStoreSettingsService store):ICheckoutService
{
    private DateTimeOffset Now=>clock.GetUtcNow();
    private static GatewayConfigurationException Error(string message,int status=400)=>new(message,status);
    private PaymentGatewayMode Mode()=>options.Value.Mode switch{"Test"=>PaymentGatewayMode.Test,"Live"=>PaymentGatewayMode.Live,_=>throw Error("Invalid checkout mode.",503)};
    private async Task Enabled(CancellationToken ct)
    {
        if(!options.Value.Enabled)throw Error("Online checkout is disabled.",503);
        var key=await credentials.ReadAsync(Mode(),ct);
        if(string.IsNullOrEmpty(key.WebhookSecret))throw Error("Payment webhook must be configured before checkout.",503);
    }
    public async Task<CheckoutAvailability> Availability(CancellationToken ct)
    {
        var enabled=options.Value.Enabled;
        if(enabled){try{await Enabled(ct);}catch(GatewayConfigurationException){enabled=false;}}
        var methods=await db.ShippingMethods.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Charge).Select(x=>new CheckoutShippingMethod(x.Id,x.Name,x.Charge,x.FreeShippingThreshold,x.EstimatedDays)).ToListAsync(ct);
        return new(enabled,Mode(),methods,enabled&&options.Value.CouponsEnabled,enabled&&options.Value.BundlesEnabled,enabled&&options.Value.WalletRedemptionEnabled,enabled&&options.Value.GiftCardRedemptionEnabled,enabled&&options.Value.LoyaltyRedemptionEnabled&&options.Value.LoyaltyRupeesPerPoint is >0 and <=100,options.Value.LoyaltyRupeesPerPoint,enabled&&options.Value.FullCreditCheckoutEnabled);
    }
    private static string Field(string? v,int max,string name,bool optional=false)
    {
        v=v?.Trim();
        if(string.IsNullOrEmpty(v)){if(optional)return "";throw Error(name+" is required.");}
        if(v.Length>max||v.Any(char.IsControl))throw Error("Invalid "+name+".");
        return v;
    }
    private static CheckoutAddress ValidateAddress(CheckoutAddress a)
    {
        if(a is null)throw Error("Shipping address required.");
        var mobile=Field(a.Mobile,20,"mobile");
        var pin=Field(a.PostalCode,6,"postal code");
        if(pin.Length!=6||!pin.All(char.IsAsciiDigit)||pin[0]=='0'||mobile.Length!=10||!mobile.All(char.IsAsciiDigit))throw Error("Use a valid 10 digit Indian mobile number and six digit PIN.");
        return new(Field(a.FullName,160,"name"),mobile,Field(a.AddressLine1,250,"address"),Field(a.AddressLine2,250,"address line 2",true),Field(a.City,100,"city"),Field(a.State,100,"state"),pin);
    }
    private async Task<CheckoutQuote> Calculate(Guid actor,CheckoutQuoteRequest request,CancellationToken ct)
    {
        BundleCheckoutSnapshot? bundle=null;
        if(request.BundleId.HasValue)
        {
            if(!options.Value.BundlesEnabled||request.BundleQuantity is <1 or >20||!string.IsNullOrWhiteSpace(request.CouponCode)||request.Items is null||request.Items.Count!=0)throw Error("Bundle requires separate checkout with no coupon or extra items.",409);
            var definition=await db.ProductBundles.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==request.BundleId&&x.IsActive&&x.BundlePrice!=null&&x.BundlePrice>0,ct)??throw Error("Bundle unavailable.",409);
            var components=await db.ProductBundleItems.AsNoTracking().Where(x=>x.ProductBundleId==definition.Id).OrderBy(x=>x.ProductVariantId).Select(x=>new CheckoutLine(x.ProductVariantId,x.Quantity)).ToArrayAsync(ct);
            if(components.Length is <1 or >50||components.Any(x=>x.Quantity<1||x.Quantity>20/request.BundleQuantity))throw Error("Invalid bundle quantity.",409);
            bundle=new(definition.Id,definition.BundleName,request.BundleQuantity,definition.BundlePrice!.Value,components);
            request=request with {Items=components.Select(x=>new CheckoutLine(x.VariantId,x.Quantity*bundle.Quantity)).ToArray()};
        }
        if(request.Items is null||request.Items.Count is <1 or >50||request.Items.Any(x=>x is null||x.VariantId==Guid.Empty||x.Quantity is <1 or >20)||request.Items.Select(x=>x.VariantId).Distinct().Count()!=request.Items.Count)throw Error("Invalid checkout items.");
        var shipping=await db.ShippingMethods.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==request.ShippingMethodId&&x.IsActive,ct)??throw Error("Shipping method is unavailable.",409);
        var lines=new List<CheckoutQuoteLine>();decimal subtotal=0,tax=0;
        foreach(var item in request.Items.OrderBy(x=>x.VariantId))
        {
            var v=await db.ProductVariants.AsNoTracking().Include(x=>x.Product).ThenInclude(x=>x.Brand).Include(x=>x.Inventory)
                .SingleOrDefaultAsync(x=>x.Id==item.VariantId&&x.IsActive&&x.Product.Status==ProductStatus.Active&&x.Product.Brand.IsActive,ct)??throw Error("Product is unavailable.",409);
            if(await db.ProductBundles.AnyAsync(x=>x.ProductId==v.ProductId,ct))throw Error("Bundle parent SKU cannot be purchased as ordinary stock.",409);
            if(v.Inventory is null||v.Inventory.AvailableQuantity<item.Quantity)throw Error("Insufficient stock for "+v.Sku+".",409);
            if(!await db.ProductCategories.AnyAsync(x=>x.ProductId==v.ProductId&&x.IsPrimary&&x.Category.IsActive,ct))throw Error("Product category is unavailable.",409);
            var rate=await db.TaxRates.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==v.Product.TaxRateId&&x.IsActive,ct)??throw Error("Tax rate must be configured for "+v.Sku+".",409);
            // Catalog selling price is tax-exclusive as defined in the order schema.
            var net=v.SellingPrice*item.Quantity;var lineTax=decimal.Round(net*rate.Rate/100m,2,MidpointRounding.AwayFromZero);
            if(v.SellingPrice+decimal.Round(v.SellingPrice*rate.Rate/100m,2,MidpointRounding.AwayFromZero)>v.Mrp)throw Error("Tax-inclusive price exceeds MRP for "+v.Sku+".",409);
            lines.Add(new(v.Id,v.Product.Name,v.Sku,item.Quantity,v.SellingPrice,rate.Rate,lineTax,net+lineTax));subtotal+=net;tax+=lineTax;
        }
        var promotion=bundle is null?await ResolvePromotion(actor,request.CouponCode,lines,ct):(Coupon:(Elvorysa.Domain.Marketing.Coupon?)null,Allocations:(decimal[]?)BundlePriceRules.Allocate(lines,bundle));
        var coupon=promotion.Coupon;
        var discount=promotion.Allocations?.Sum()??0m;
        if(promotion.Allocations is {} allocated)
        {
            for(var i=0;i<lines.Count;i++)
            {
                var line=lines[i];var net=line.UnitPrice*line.Quantity-allocated[i];
                var lineTax=CheckoutDiscountRules.Round(net*line.TaxRate/100m);
                lines[i]=line with {Discount=allocated[i],TaxAmount=lineTax,Total=net+lineTax};
            }
            tax=lines.Sum(x=>x.TaxAmount);
        }
        // Preserve the existing pre-discount free-delivery threshold.
        var charge=shipping.FreeShippingThreshold.HasValue&&subtotal>=shipping.FreeShippingThreshold.Value?0:shipping.Charge;
        var total=subtotal-discount+tax+charge;
        if(request.WalletAmount!=0&&!options.Value.WalletRedemptionEnabled||request.GiftCardAmount!=0&&!options.Value.GiftCardRedemptionEnabled)
            throw Error("Reward checkout is disabled.",409);
        await RewardLifecycle.Funding(db,actor,request.WalletAmount,request.GiftCardCode,request.GiftCardAmount,Now,ct);
        var loyalty=await LoyaltyRedemption.Validate(db,actor,request.LoyaltyPoints,options.Value,Now,ct);
        var online=total-request.WalletAmount-request.GiftCardAmount-loyalty;
        if(online==0&&options.Value.FullCreditCheckoutEnabled&&loyalty==0&&total>0)
            _=RewardAllocationRules.AllocateInternal(lines.Select(x=>x.Total).Append(charge).ToArray(),lines.Select(x=>x.Quantity).Append(0).ToArray(),new(0,request.WalletAmount,0,request.GiftCardAmount));
        else _=RazorpayPaymentRules.ToMinor(online);
        if(loyalty>0)_=RewardAllocationRules.AllocatePoints(lines.Select(x=>x.Total).Append(charge).ToArray(),lines.Select(x=>x.Quantity).Append(0).ToArray(),new(online,request.WalletAmount,loyalty,request.GiftCardAmount),request.LoyaltyPoints,options.Value.LoyaltyRupeesPerPoint!.Value);
        else if(online>0&&(request.WalletAmount>0||request.GiftCardAmount>0))
            _=RewardAllocationRules.AllocateMixed(lines.Select(x=>x.Total).Append(charge).ToArray(),lines.Select(x=>x.Quantity).Append(0).ToArray(),new(online,request.WalletAmount,0,request.GiftCardAmount));
        return new(lines,subtotal,tax,charge,online,discount,coupon?.Code,coupon?.Automatic??false,bundle,request.WalletAmount,request.GiftCardAmount,request.LoyaltyPoints,loyalty);
    }
    private async Task<(Elvorysa.Domain.Marketing.Coupon? Coupon,decimal[]? Allocations)> ResolvePromotion(Guid actor,string? code,IReadOnlyList<CheckoutQuoteLine> lines,CancellationToken ct)
    {
        var manual=!string.IsNullOrWhiteSpace(code);
        if(!options.Value.CouponsEnabled)
        {
            if(manual)throw Error("Coupon checkout is disabled.",409);
            return (null,null);
        }
        if(!manual&&!options.Value.AutomaticPromotionsEnabled)return (null,null);
        code=code?.Trim().ToUpperInvariant();
        if(manual&&(code!.Length>100||code.Any(c=>!char.IsAsciiLetterOrDigit(c)&&c!='_'&&c!='-')))throw Error("Invalid coupon code.");
        var now=Now;
        var query=db.Coupons.AsNoTracking().Where(x=>x.IsActive&&(!x.StartsAt.HasValue||x.StartsAt<=now)&&(!x.ExpiresAt.HasValue||x.ExpiresAt>now));
        query=manual?query.Where(x=>!x.Automatic&&x.Code==code):query.Where(x=>x.Automatic);
        var candidates=await query.OrderBy(x=>x.Code).Take(101).ToListAsync(ct);
        if(candidates.Count>100)throw Error("Too many active promotions; contact support.",409);
        var variantIds=lines.Select(x=>x.VariantId).ToArray();
        var variants=await db.ProductVariants.AsNoTracking().Where(x=>variantIds.Contains(x.Id)).Select(x=>new{x.Id,x.ProductId}).ToDictionaryAsync(x=>x.Id,x=>x.ProductId,ct);
        var productIds=variants.Values.Distinct().ToArray();
        var memberships=await db.ProductCategories.AsNoTracking().Where(x=>productIds.Contains(x.ProductId)&&x.Category.IsActive).Select(x=>new{x.ProductId,x.CategoryId}).ToListAsync(ct);
        Elvorysa.Domain.Marketing.Coupon? best=null;decimal[]? bestAllocation=null;decimal bestBenefit=0;
        foreach(var coupon in candidates)
        {
            var products=await db.CouponProducts.Where(x=>x.CouponId==coupon.Id).Select(x=>x.ProductId).ToArrayAsync(ct);
            var categories=await db.CouponCategories.Where(x=>x.CouponId==coupon.Id).Select(x=>x.CategoryId).ToArrayAsync(ct);
            // Product and category selections form a union. No selection means store-wide.
            var eligible=lines.Select(x=>products.Length==0&&categories.Length==0||products.Contains(variants[x.VariantId])||
                memberships.Any(m=>m.ProductId==variants[x.VariantId]&&categories.Contains(m.CategoryId))).ToArray();
            var allocation=PromotionRules.Calculate(lines,eligible,coupon.DiscountType,coupon.DiscountValue,coupon.MinOrder,coupon.MaxDiscount,coupon.MinQuantity,coupon.BuyQuantity,coupon.GetQuantity);
            if(allocation is null)continue;
            var uses=from u in db.CouponUsages.AsNoTracking() join o in db.Orders.AsNoTracking() on u.OrderId equals o.Id
                     where u.CouponId==coupon.Id&&o.OrderStatus!="Cancelled" select u;
            if(coupon.UsageLimit.HasValue&&await uses.CountAsync(ct)>=coupon.UsageLimit.Value)continue;
            if(coupon.PerUserLimit.HasValue&&await uses.CountAsync(x=>x.UserId==actor,ct)>=coupon.PerUserLimit.Value)continue;
            // Rank by tax-inclusive saving, not just pre-tax discount.
            var benefit=lines.Select((l,i)=>allocation[i]+l.TaxAmount-CheckoutDiscountRules.Round((l.UnitPrice*l.Quantity-allocation[i])*l.TaxRate/100m)).Sum();
            if(benefit>bestBenefit){best=coupon;bestAllocation=allocation;bestBenefit=benefit;}
        }
        if(manual&&best is null)throw Error("Coupon is invalid, exhausted or not eligible for these items.",409);
        return (best,bestAllocation);
    }
    public async Task<CheckoutQuote> Quote(Guid actor,CheckoutQuoteRequest request,CancellationToken ct){await Enabled(ct);return await Calculate(actor,request,ct);}
    private async Task<CheckoutOrderDto> Dto(Order order,CancellationToken ct)
    {
        var lines=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==order.Id).OrderBy(x=>x.Id).Select(x=>new CheckoutQuoteLine(x.ProductVariantId,x.ProductName,x.Sku,x.Quantity,x.UnitPrice,x.TaxRate,x.TaxAmount,x.Total,x.Discount)).ToListAsync(ct);
        return new(order.Id,order.OrderNumber,order.OrderStatus,order.PaymentStatus,order.GrandTotal,lines,order.Subtotal,order.Tax,order.Shipping,order.CreatedAt,order.Discount,order.CouponCode,order.BundleSnapshot is null?null:System.Text.Json.JsonSerializer.Deserialize<BundleCheckoutSnapshot>(order.BundleSnapshot),order.Wallet,order.GiftCardAmount,order.Loyalty>0?System.Text.Json.JsonSerializer.Deserialize<TenderAllocationSnapshot>(order.TenderAllocationJson!)?.LoyaltyLots?.Sum(x=>x.Points)??0:0,order.Loyalty,order.CancellationRequestedAt);
    }
    public async Task<CheckoutOrderDto> Place(Guid actor,PlaceCheckoutOrderRequest request,CancellationToken ct)
    {
        if(request.RequestId==Guid.Empty)throw Error("Checkout request ID required.");
        var address=ValidateAddress(request.Address);
        await using var tx=await db.Database.BeginTransactionAsync(ct);await StockWriteLock.AcquireAsync(db,ct);
        var existing=await db.Orders.SingleOrDefaultAsync(x=>x.Id==request.RequestId,ct);
        if(existing is not null)
        {
            if(existing.UserId!=actor)throw Error("Order not found.",404);
            // Same request UUID always returns the persisted order. Never creates another.
            var saved=await Dto(existing,ct);await tx.CommitAsync(ct);return saved;
        }
        await Enabled(ct);
        if(await db.Orders.AnyAsync(x=>x.UserId==actor&&x.OrderStatus=="Confirmed"&&(x.PaymentStatus=="Pending"||x.PaymentStatus=="Authorized"),ct))
            throw Error("Complete your existing unpaid order first. Contact support for cancellation.",409);
        Elvorysa.Domain.Shopping.Cart? cart=null;
        if(request.BundleId.HasValue&&request.CartId.HasValue)throw Error("Bundle checkout cannot convert a shopping cart.",409);
        if(request.CartId.HasValue)
        {
            cart=await db.Carts.SingleOrDefaultAsync(x=>x.Id==request.CartId&&x.UserId==actor&&x.Status=="Active",ct)??throw Error("Cart no longer active.",409);
            if(cart.CouponId.HasValue)throw Error("Coupon checkout is not available.",409);
            var cartLines=await db.CartItems.AsNoTracking().Where(x=>x.CartId==cart.Id).Select(x=>new CheckoutLine(x.ProductVariantId,x.Quantity)).ToListAsync(ct);
            if(request.Items is null||!cartLines.OrderBy(x=>x.VariantId).SequenceEqual(request.Items.OrderBy(x=>x.VariantId)))throw Error("Cart changed. Refresh checkout.",409);
        }
        var quote=await Calculate(actor,new(request.Items,request.ShippingMethodId,request.CouponCode,request.BundleId,request.BundleQuantity,request.WalletAmount,request.GiftCardCode,request.GiftCardAmount,request.LoyaltyPoints),ct);
        if(request.BundleId.HasValue&&(request.ExpectedBundle is not {} expected||quote.Bundle is not {} actual||
            expected.Id!=actual.Id||expected.Name!=actual.Name||expected.Quantity!=actual.Quantity||expected.UnitPrice!=actual.UnitPrice||
            expected.Components is null||!expected.Components.OrderBy(x=>x.VariantId).SequenceEqual(actual.Components.OrderBy(x=>x.VariantId))))
            throw Error("Bundle composition or price changed. Review a fresh quote.",409);
        if(quote.LoyaltyAmount!=request.LoyaltyAmount||quote.Total!=request.ExpectedTotal)throw Error("Price changed. Review a fresh quote before placing the order.",409);
        var order=new Order{Id=request.RequestId,UserId=actor,OrderNumber="EL-"+request.RequestId.ToString("N"),Subtotal=quote.Subtotal,Discount=quote.Discount,CouponCode=quote.CouponCode,Tax=quote.Tax,Shipping=quote.Shipping,GrandTotal=quote.Total,Wallet=quote.WalletAmount,GiftCardAmount=quote.GiftCardAmount,Loyalty=quote.LoyaltyAmount,CreatedAt=Now,PlacedAt=Now};
        if(quote.Bundle is not null)order.BundleSnapshot=System.Text.Json.JsonSerializer.Serialize(quote.Bundle);
        var business=await store.Business(ct);
        order.ReturnWindowDays=business.ReturnWindowDays;
        if(!string.IsNullOrWhiteSpace(business.Gstin)&&!string.IsNullOrWhiteSpace(business.LegalName))
            order.GstSellerSnapshot=System.Text.Json.JsonSerializer.Serialize(new GstInvoiceSeller(business.LegalName,business.TradeName,business.Gstin,business.Address,business.City,business.StateCode,business.PostalCode,business.InvoicePrefix,business.ShippingGstInclusiveApproved));
        db.Orders.Add(order);var items=new List<OrderItem>();
        foreach(var line in quote.Items)
        {
            var product=await db.ProductVariants.Where(x=>x.Id==line.VariantId).Select(x=>new {Brand=x.Product.Brand.Name,Hsn=x.Product.HsnCode}).SingleAsync(ct);
            items.Add(new OrderItem{OrderId=order.Id,ProductVariantId=line.VariantId,ProductName=line.ProductName,BrandName=product.Brand,HsnSnapshot=product.Hsn,Sku=line.Sku,Quantity=line.Quantity,UnitPrice=line.UnitPrice,Discount=line.Discount,TaxRate=line.TaxRate,TaxAmount=line.TaxAmount,Total=line.Total,CreatedAt=Now});
        }
        // Planned tender snapshot, not proof of payment capture.
        var payable=items.Select(x=>x.Total).Append(order.Shipping).ToArray();
        var sources=await RewardLifecycle.Funding(db,actor,order.Wallet,request.GiftCardCode,order.GiftCardAmount,Now,ct);
        var tender=new RewardTender(order.GrandTotal,order.Wallet,order.Loyalty,order.GiftCardAmount);
        var unitAllocation=order.Loyalty>0?RewardAllocationRules.AllocatePoints(payable,items.Select(x=>x.Quantity).Append(0).ToArray(),tender,quote.LoyaltyPoints,options.Value.LoyaltyRupeesPerPoint!.Value):order.GrandTotal==0?RewardAllocationRules.AllocateInternal(payable,items.Select(x=>x.Quantity).Append(0).ToArray(),tender):null;
        var allocation=unitAllocation is not null?unitAllocation.Select(RewardAllocationRules.Sum).ToArray():RewardLifecycle.Mixed(order)?RewardAllocationRules.AllocateMixed(payable,items.Select(x=>x.Quantity).Append(0).ToArray(),tender):RewardAllocationRules.Allocate(payable,tender);
        RewardLifecycle.Reserve(db,order,sources.Wallet,sources.Gift,Now);
        Guid? loyaltyAccount=null;LoyaltyLotUse[]? loyaltyLots=null;
        if(order.Loyalty>0){var reserved=await LoyaltyRedemption.Reserve(db,order,quote.LoyaltyPoints,clock,ct);loyaltyAccount=reserved.AccountId;loyaltyLots=reserved.Lots;}
        var tenderLines=items.Select((x,i)=>new Elvorysa.Application.Rewards.TenderAllocationLine(x.Id,x.Total,allocation[i],unitAllocation?[i]))
            .Append(new(null,order.Shipping,allocation[^1],unitAllocation?[^1])).ToArray();
        order.TenderAllocationJson=System.Text.Json.JsonSerializer.Serialize(new Elvorysa.Application.Rewards.TenderAllocationSnapshot(1,tenderLines,sources.Wallet?.Id,sources.Gift?.Id,Mode().ToString(),loyaltyAccount,loyaltyAccount.HasValue?options.Value.LoyaltyRupeesPerPoint:null,loyaltyLots));
        db.OrderItems.AddRange(items);
        if(quote.CouponCode is not null)
        {
            var couponId=await db.Coupons.Where(x=>x.Code==quote.CouponCode).Select(x=>x.Id).SingleAsync(ct);
            db.CouponUsages.Add(new Elvorysa.Domain.Marketing.CouponUsage{CouponId=couponId,UserId=actor,OrderId=order.Id,Discount=quote.Discount,CreatedAt=Now,UsedAt=Now});
        }
        db.OrderAddresses.Add(new OrderAddress{OrderId=order.Id,Type="Shipping",FullName=address.FullName,Mobile=address.Mobile,AddressLine1=address.AddressLine1,AddressLine2=address.AddressLine2,City=address.City,State=address.State,PostalCode=address.PostalCode,Country="IN",CreatedAt=Now});
        await db.SaveChangesAsync(ct);
        foreach(var item in items)await stock.ReserveAsync(item.Id,item.Id,actor,ct);
        if(cart is not null){cart.Status="Converted";cart.UpdatedAt=Now;}
        order.OrderStatus="Confirmed";order.UpdatedAt=Now;
        if(order.GrandTotal==0)
        {
            await RewardLifecycle.Verify(db,order,Mode().ToString(),ct);
            var paid=new Elvorysa.Domain.Fulfillment.Payment{OrderId=order.Id,Method="StoreCredits",Gateway="StoreCredits",Amount=order.Wallet+order.GiftCardAmount,Status="Paid",TransactionId=order.Id.ToString("N"),PaidAt=Now,CreatedAt=Now};
            db.Payments.Add(paid);order.PaymentStatus="Paid";
            db.PaymentTransactions.Add(new Elvorysa.Domain.Fulfillment.PaymentTransaction{PaymentId=paid.Id,Type="StoreCreditsCaptured",GatewayReference=paid.TransactionId,Amount=paid.Amount,Status="Paid",CreatedAt=Now,ResponseJson=System.Text.Json.JsonSerializer.Serialize(new{Mode=Mode()})});
            if(Mode()==PaymentGatewayMode.Live)Elvorysa.Persistence.Settings.EmailOutboxWriter.Order(db,"PAYMENT_CONFIRMED",order,paid.Id.ToString("N"),Now,("Amount",Elvorysa.Persistence.Settings.EmailOutboxWriter.Money(paid.Amount)));
        }
        if(Mode()==PaymentGatewayMode.Live)Elvorysa.Persistence.Settings.EmailOutboxWriter.Order(db,"ORDER_CONFIRMED",order,order.Id.ToString("N"),Now);
        db.OrderStatusHistory.Add(new OrderStatusHistory{OrderId=order.Id,PreviousStatus="Pending",NewStatus="Confirmed",Remarks=order.GrandTotal==0?"Stock reserved; store credits settled.":"Stock reserved; awaiting online payment.",ChangedBy=actor,CreatedAt=Now});
        await db.SaveChangesAsync(ct);var dto=await Dto(order,ct);await tx.CommitAsync(ct);return dto;
    }
    public async Task<CheckoutOrderDto> Get(Guid actor,Guid id,CancellationToken ct)=>await Dto(await db.Orders.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id&&x.UserId==actor,ct)??throw Error("Order not found.",404),ct);
    public async Task<PageResult<CheckoutOrderDto>> List(Guid actor,int page,CancellationToken ct)
    {
        if(page is <1 or >10000)throw Error("Invalid page.");
        var q=db.Orders.AsNoTracking().Where(x=>x.UserId==actor);var rows=await q.OrderByDescending(x=>x.CreatedAt).ThenByDescending(x=>x.Id).Skip((page-1)*24).Take(24).ToListAsync(ct);
        var result=new List<CheckoutOrderDto>();foreach(var order in rows)result.Add(await Dto(order,ct));return new(result,await q.CountAsync(ct),page,24);
    }
}
