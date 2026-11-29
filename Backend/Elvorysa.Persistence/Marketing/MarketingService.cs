using Elvorysa.Application.Marketing;
using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Domain.Marketing;
using Elvorysa.Domain.Shopping;
using Elvorysa.Domain.Catalog;
using Elvorysa.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Elvorysa.Application.Payments;
using Microsoft.Extensions.Options;

namespace Elvorysa.Persistence.Marketing;

public sealed class MarketingService(ElvorysaDbContext db,TimeProvider clock,IOptions<RazorpayCheckoutOptions> checkout):IMarketingService
{
    private DateTimeOffset Now=>clock.GetUtcNow();
    private static CatalogException Missing()=>new("Marketing record not found.",404);
    private async Task<IDbContextTransaction> Lock(CancellationToken ct)
    {
        var tx=await db.Database.BeginTransactionAsync(ct);
        try{await Elvorysa.Persistence.Inventory.StockWriteLock.AcquireAsync(db,ct);return tx;}
        catch{await tx.DisposeAsync();throw;}
    }
    private void Audit(Guid actor,Guid id,string entity,string action)=>db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityId=id,EntityName=entity,Action=action,CreatedAt=Now});
    private static string Term(MarketingSearch s)=>s.Query?.Trim().ToUpperInvariant()??"";
    private static async Task<PageResult<T>> Page<T>(IQueryable<T> q,MarketingSearch s,CancellationToken ct)
        =>new(await q.Skip((s.Page-1)*s.PageSize).Take(s.PageSize).ToListAsync(ct),await q.CountAsync(ct),s.Page,s.PageSize);
    private static CouponDto CouponRow(Coupon x,int used,Guid[] products,Guid[] categories)=>new(x.Id,x.Code,x.DiscountType,x.DiscountValue,x.MinOrder,x.MaxDiscount,x.UsageLimit,x.PerUserLimit,x.StartsAt,x.ExpiresAt,x.IsActive,used,x.Automatic,x.MinQuantity,x.BuyQuantity,x.GetQuantity,products,categories);
    public Task<PageResult<CouponDto>> Coupons(MarketingSearch s,CancellationToken ct)
    {
        var term=Term(s);
        return Page(db.Coupons.AsNoTracking().Where(x=>term==""||x.Code.ToUpper().Contains(term)).OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id)
            .Select(x=>new CouponDto(x.Id,x.Code,x.DiscountType,x.DiscountValue,x.MinOrder,x.MaxDiscount,x.UsageLimit,x.PerUserLimit,x.StartsAt,x.ExpiresAt,x.IsActive,db.CouponUsages.Count(u=>u.CouponId==x.Id),x.Automatic,x.MinQuantity,x.BuyQuantity,x.GetQuantity,db.CouponProducts.Where(p=>p.CouponId==x.Id).Select(p=>p.ProductId).ToArray(),db.CouponCategories.Where(c=>c.CouponId==x.Id).Select(c=>c.CategoryId).ToArray())),s,ct);
    }
    public async Task<CouponDto> SaveCoupon(Guid? id,CouponInput input,Guid actor,CancellationToken ct)
    {
        if(input.IsActive&&(!checkout.Value.CouponsEnabled||input.Automatic&&!checkout.Value.AutomaticPromotionsEnabled))throw new CatalogException("Coupon redemption is disabled in server configuration.");
        await using var tx=await Lock(ct);
        var code=input.Code.Trim().ToUpperInvariant();
        if(await db.Coupons.IgnoreQueryFilters().AnyAsync(x=>x.Code.ToUpper()==code&&x.Id!=id,ct))throw new CatalogException("Coupon code already exists.",409);
        var row=id.HasValue?await db.Coupons.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing():new Coupon{CreatedBy=actor,CreatedAt=Now};
        var used=id.HasValue?await db.CouponUsages.CountAsync(x=>x.CouponId==row.Id,ct):0;
        var products=await db.CouponProducts.IgnoreQueryFilters().Where(x=>x.CouponId==row.Id).ToListAsync(ct);
        var categories=await db.CouponCategories.IgnoreQueryFilters().Where(x=>x.CouponId==row.Id).ToListAsync(ct);
        if(used>0)
        {
            if(input.IsActive||row.Automatic!=input.Automatic||row.MinQuantity!=input.MinQuantity||row.BuyQuantity!=input.BuyQuantity||row.GetQuantity!=input.GetQuantity||!products.Where(x=>!x.IsDeleted).Select(x=>x.ProductId).ToHashSet().SetEquals(input.ProductIds)||!categories.Where(x=>!x.IsDeleted).Select(x=>x.CategoryId).ToHashSet().SetEquals(input.CategoryIds)||row.Code!=code||row.DiscountType!=input.DiscountType||row.DiscountValue!=input.DiscountValue||row.MinOrder!=input.MinOrder||row.MaxDiscount!=input.MaxDiscount||row.UsageLimit!=input.UsageLimit||row.PerUserLimit!=input.PerUserLimit||row.StartsAt!=input.StartsAt||row.ExpiresAt!=input.ExpiresAt)
                throw new CatalogException("Used coupons may only be deactivated without changing their terms.",409);
        }
        if(used==0)
        {
            if(await db.Products.CountAsync(x=>input.ProductIds.Contains(x.Id),ct)!=input.ProductIds.Length||
                await db.Categories.CountAsync(x=>input.CategoryIds.Contains(x.Id),ct)!=input.CategoryIds.Length)
                throw new CatalogException("Invalid promotion scope.");
            foreach(var p in products){p.IsDeleted=!input.ProductIds.Contains(p.ProductId);p.UpdatedAt=Now;}
            foreach(var c in categories){c.IsDeleted=!input.CategoryIds.Contains(c.CategoryId);c.UpdatedAt=Now;}
            foreach(var pid in input.ProductIds.Where(pid=>!products.Any(x=>x.ProductId==pid)))
                db.CouponProducts.Add(new CouponProduct{CouponId=row.Id,ProductId=pid,CreatedAt=Now});
            foreach(var cid in input.CategoryIds.Where(cid=>!categories.Any(x=>x.CategoryId==cid)))
                db.CouponCategories.Add(new CouponCategory{CouponId=row.Id,CategoryId=cid,CreatedAt=Now});
        }
        if(!id.HasValue)db.Coupons.Add(row);
        row.Automatic=input.Automatic;row.MinQuantity=input.MinQuantity;row.BuyQuantity=input.BuyQuantity;row.GetQuantity=input.GetQuantity;
        row.Code=code;row.DiscountType=input.DiscountType;row.DiscountValue=input.DiscountValue;row.MinOrder=input.MinOrder;
        row.MaxDiscount=input.MaxDiscount;row.UsageLimit=input.UsageLimit;row.PerUserLimit=input.PerUserLimit;
        row.StartsAt=input.StartsAt?.ToUniversalTime();row.ExpiresAt=input.ExpiresAt?.ToUniversalTime();row.IsActive=input.IsActive;row.UpdatedAt=Now;row.UpdatedBy=actor;
        Audit(actor,row.Id,"Coupon",id.HasValue?"CouponUpdated":"CouponCreated");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return CouponRow(row,used,input.ProductIds,input.CategoryIds);
    }
    public async Task ArchiveCoupon(Guid id,Guid actor,CancellationToken ct)
    {
        await using var tx=await Lock(ct);
        var row=await db.Coupons.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();
        if(row.IsActive||await db.CouponUsages.AnyAsync(x=>x.CouponId==id,ct)||await db.Carts.AnyAsync(x=>x.CouponId==id&&x.Status=="Active",ct))throw new CatalogException("Coupon is active, referenced or redeemed.",409);
        row.IsDeleted=true;row.UpdatedAt=Now;row.UpdatedBy=actor;Audit(actor,id,"Coupon","CouponDraftArchived");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }
    public async Task<PageResult<BundleDto>> Bundles(MarketingSearch s,CancellationToken ct)
    {
        var term=Term(s);
        var page=await Page((from b in db.ProductBundles.AsNoTracking()
                     join p in db.Products.AsNoTracking() on b.ProductId equals p.Id
                     where term==""||b.BundleName.ToUpper().Contains(term)||p.Name.ToUpper().Contains(term)
                     orderby b.CreatedAt descending,b.Id
                     select new BundleDto(b.Id,b.ProductId,p.Name,b.BundleName,b.IsActive,db.ProductBundleItems.Where(i=>i.ProductBundleId==b.Id).OrderBy(i=>i.Id).Select(i=>new BundleItemInput(i.ProductVariantId,i.Quantity)).ToArray(),b.BundlePrice)),s,ct);
        var result=new List<BundleDto>();
        foreach(var b in page.Items){var preview=await BundlePreview(b.Items,ct);result.Add(b with {ComponentSubtotal=preview.Subtotal,Capacity=preview.Capacity});}
        return new(result,page.TotalCount,page.Page,page.PageSize);
    }
    public Task<PageResult<BundleOption>> Variants(MarketingSearch s,CancellationToken ct)
    {
        var term=Term(s);
        return Page(db.ProductVariants.AsNoTracking().Where(x=>x.IsActive&&(term==""||x.Sku.ToUpper().Contains(term)||x.Product.Name.ToUpper().Contains(term))).OrderBy(x=>x.Sku).ThenBy(x=>x.Id)
            .Select(x=>new BundleOption(x.Id,x.Product.Name+" — "+x.Sku)),s,ct);
    }
    public async Task<BundleDto> SaveBundle(Guid? id,BundleInput input,Guid actor,CancellationToken ct)
    {
        await using var tx=await Lock(ct);
        var product=await db.Products.SingleOrDefaultAsync(x=>x.Id==input.ProductId,ct)??throw new CatalogException("Parent product not found.",404);
        if(product.Status==ProductStatus.Active)throw new CatalogException("Choose a non-active parent product for the separately published bundle.");
        if(await db.ProductBundles.IgnoreQueryFilters().AnyAsync(x=>x.ProductId==product.Id&&x.Id!=id,ct))throw new CatalogException("A bundle definition already exists for this parent product.",409);
        var ids=input.Items.Select(x=>x.VariantId).ToArray();
        var variants=await db.ProductVariants.AsNoTracking().Where(x=>ids.Contains(x.Id)&&x.IsActive).Select(x=>new{x.Id,x.ProductId}).ToListAsync(ct);
        if(variants.Count!=ids.Length||variants.Any(x=>x.ProductId==product.Id))throw new CatalogException("Choose existing component SKUs other than the parent.");
        var componentProducts=variants.Select(x=>x.ProductId).ToArray();
        if(await db.ProductBundles.AnyAsync(x=>componentProducts.Contains(x.ProductId),ct))throw new CatalogException("Nested bundles are not supported.");
        var row=id.HasValue?await db.ProductBundles.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing():new ProductBundle{CreatedBy=actor,CreatedAt=Now};
        if(input.IsActive&&!checkout.Value.BundlesEnabled)throw new CatalogException("Bundle checkout is disabled in server configuration.");
        var preview=await BundlePreview(input.Items,ct);
        if(input.IsActive&&(input.BundlePrice is null||preview.Subtotal is null||input.BundlePrice>preview.Subtotal||input.Items.Any(x=>x.Quantity>20)))throw new CatalogException("Active bundles require valid sellable component SKUs, at most 20 units each, and a price no higher than the component subtotal.");
        if(id.HasValue&&row.ProductId!=input.ProductId)throw new CatalogException("Parent product cannot be changed.");
        if(!id.HasValue)db.ProductBundles.Add(row);
        row.ProductId=product.Id;row.BundleName=input.Name.Trim();row.BundlePrice=input.BundlePrice;row.IsActive=input.IsActive;row.UpdatedAt=Now;row.UpdatedBy=actor;
        var existing=await db.ProductBundleItems.IgnoreQueryFilters().Where(x=>x.ProductBundleId==row.Id).ToListAsync(ct);
        foreach(var item in existing){item.IsDeleted=!ids.Contains(item.ProductVariantId);item.UpdatedAt=Now;}
        foreach(var inputItem in input.Items)
        {
            var item=existing.FirstOrDefault(x=>x.ProductVariantId==inputItem.VariantId);
            if(item is null){item=new ProductBundleItem{ProductBundleId=row.Id,ProductVariantId=inputItem.VariantId,CreatedAt=Now};db.ProductBundleItems.Add(item);}
            item.IsDeleted=false;item.Quantity=inputItem.Quantity;
        }
        Audit(actor,row.Id,"ProductBundle",id.HasValue?"BundleUpdated":"BundleCreated");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        return new(row.Id,product.Id,product.Name,row.BundleName,row.IsActive,input.Items,row.BundlePrice,preview.Subtotal,preview.Capacity);
    }
    public async Task ArchiveBundle(Guid id,Guid actor,CancellationToken ct)
    {
        await using var tx=await Lock(ct);
        var row=await db.ProductBundles.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();
        if(row.IsActive)throw new CatalogException("Deactivate the bundle before archiving.",409);
        row.IsDeleted=true;row.UpdatedAt=Now;row.UpdatedBy=actor;Audit(actor,id,"ProductBundle","BundleDraftArchived");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }
    private async Task<(decimal? Subtotal,int Capacity,string[] Names)> BundlePreview(BundleItemInput[] items,CancellationToken ct)
    {
        if(items.Length==0||items.Any(x=>x.Quantity<=0)||items.Select(x=>x.VariantId).Distinct().Count()!=items.Length)return (null,0,[]);
        var ids=items.Select(x=>x.VariantId).ToArray();
        var variants=await db.ProductVariants.AsNoTracking().Where(x=>ids.Contains(x.Id)&&x.IsActive&&x.Product.Status==ProductStatus.Active&&x.Product.Brand.IsActive&&
            x.Product.Categories.Any(c=>c.IsPrimary&&c.Category.IsActive)&&!db.ProductBundles.Any(b=>b.ProductId==x.ProductId))
            .Select(x=>new{x.Id,x.Sku,x.Product.Name,x.SellingPrice,Available=x.Inventory==null?0:x.Inventory.AvailableQuantity}).ToListAsync(ct);
        if(variants.Count!=ids.Length)return (null,0,[]);
        decimal subtotal=0;var capacity=20;var names=new List<string>();
        foreach(var item in items)
        {
            var v=variants.Single(x=>x.Id==item.VariantId);
            subtotal+=v.SellingPrice*item.Quantity;
            capacity=Math.Min(capacity,Math.Min(v.Available,20)/item.Quantity);
            names.Add(v.Name+" ("+v.Sku+") × "+item.Quantity);
        }
        return (subtotal,Math.Max(0,capacity),names.ToArray());
    }
    public async Task<PublicOffersDto> PublicOffers(CancellationToken ct)
    {
        if(!checkout.Value.Enabled)return new([],[]);
        var now=Now;
        PublicOfferDto[] offers=checkout.Value.CouponsEnabled&&checkout.Value.AutomaticPromotionsEnabled
            ?await db.Coupons.AsNoTracking().Where(x=>x.Automatic&&x.IsActive&&(!x.StartsAt.HasValue||x.StartsAt<=now)&&(!x.ExpiresAt.HasValue||x.ExpiresAt>now))
                .OrderBy(x=>x.Code).Take(100).Select(x=>new PublicOfferDto(x.Code,x.DiscountType,x.DiscountValue,x.MinQuantity,x.MinOrder,x.MaxDiscount,x.BuyQuantity,x.GetQuantity,
                    db.CouponProducts.Any(p=>p.CouponId==x.Id)||db.CouponCategories.Any(c=>c.CouponId==x.Id),x.ExpiresAt)).ToArrayAsync(ct):[];
        var bundles=new List<PublicBundleDto>();
        if(checkout.Value.BundlesEnabled)
        {
            var rows=await db.ProductBundles.AsNoTracking().Where(x=>x.IsActive&&x.BundlePrice!=null&&x.BundlePrice>0).OrderBy(x=>x.BundleName).ThenBy(x=>x.Id).Take(100).ToListAsync(ct);
            foreach(var row in rows)
            {
                var items=await db.ProductBundleItems.AsNoTracking().Where(x=>x.ProductBundleId==row.Id).Select(x=>new BundleItemInput(x.ProductVariantId,x.Quantity)).ToArrayAsync(ct);
                var preview=await BundlePreview(items,ct);
                if(preview.Subtotal.HasValue&&row.BundlePrice<=preview.Subtotal&&preview.Capacity>0)
                    bundles.Add(new(row.Id,row.BundleName,row.BundlePrice!.Value,preview.Capacity,preview.Names));
            }
        }
        return new(offers,bundles.ToArray());
    }
    private IQueryable<ReviewDto> ReviewRows(IQueryable<ProductReview> q)
        =>from r in q join p in db.Products.AsNoTracking() on r.ProductId equals p.Id
          orderby r.CreatedAt descending,r.Id
          select new ReviewDto(r.Id,r.ProductId,p.Name,r.Rating,r.Title,r.Comment,r.Status,r.CreatedAt);
    public Task<PageResult<ReviewDto>> Reviews(MarketingSearch s,CancellationToken ct)
    {
        var term=Term(s);
        return Page(ReviewRows(db.ProductReviews.AsNoTracking().Where(x=>term==""||x.Status.ToUpper().Contains(term)||(x.Title!=null&&x.Title.ToUpper().Contains(term))||(x.Comment!=null&&x.Comment.ToUpper().Contains(term))||db.Products.Any(p=>p.Id==x.ProductId&&p.Name.ToUpper().Contains(term)))),s,ct);
    }
    public async Task Moderate(Guid id,string status,Guid actor,CancellationToken ct)
    {
        await using var tx=await Lock(ct);
        if(status is not ("Approved" or "Rejected"))throw new CatalogException("Invalid review status.");
        var row=await db.ProductReviews.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();
        row.Status=status;row.UpdatedAt=Now;Audit(actor,id,"ProductReview","Review"+status);
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }
    private IQueryable<Product> VisibleProducts()=>db.Products.AsNoTracking().Where(p=>p.Status==ProductStatus.Active&&p.Brand.IsActive&&p.Categories.Any(c=>c.IsPrimary&&c.Category.IsActive));
    public async Task<PageResult<ReviewDto>> PublicReviews(Guid productId,MarketingSearch s,CancellationToken ct)
    {
        if(!await VisibleProducts().AnyAsync(p=>p.Id==productId,ct))throw Missing();
        return await Page(ReviewRows(db.ProductReviews.AsNoTracking().Where(r=>r.ProductId==productId&&r.Status=="Approved"&&r.OrderItemId!=null)),s,ct);
    }
    public async Task<ReviewDto> SubmitReview(Guid productId,ReviewInput input,Guid actor,CancellationToken ct)
    {
        await using var tx=await Lock(ct);
        var product=await VisibleProducts().SingleOrDefaultAsync(x=>x.Id==productId,ct)??throw Missing();
        var eligible=await (from i in db.OrderItems.AsNoTracking() join o in db.Orders.AsNoTracking() on i.OrderId equals o.Id
                            join v in db.ProductVariants.IgnoreQueryFilters() on i.ProductVariantId equals v.Id
                            where o.UserId==actor&&o.OrderStatus=="Delivered"&&o.PaymentStatus=="Paid"&&v.ProductId==productId
                            orderby o.CreatedAt descending select (Guid?)i.Id).FirstOrDefaultAsync(ct);
        if(!eligible.HasValue)throw new CatalogException("Only customers with a delivered, paid purchase can review this product.",403);
        if(await db.ProductReviews.IgnoreQueryFilters().AnyAsync(x=>x.UserId==actor&&x.ProductId==productId,ct))throw new CatalogException("You have already submitted a review for this product.",409);
        var row=new ProductReview{UserId=actor,ProductId=productId,OrderItemId=eligible,Rating=input.Rating,Title=input.Title?.Trim(),Comment=input.Comment?.Trim(),Status="Pending",CreatedAt=Now};
        db.ProductReviews.Add(row);Audit(actor,row.Id,"ProductReview","ReviewSubmitted");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        return new(row.Id,productId,product.Name,row.Rating,row.Title,row.Comment,row.Status,row.CreatedAt);
    }
    public Task<PageResult<AbandonedCartDto>> AbandonedCarts(MarketingSearch s,CancellationToken ct)
    {
        var cutoff=Now.AddHours(-24);var term=Term(s);
        var carts=db.Carts.AsNoTracking().Where(c=>c.Status=="Abandoned"||(c.Status=="Active"&&(c.UpdatedAt??c.CreatedAt)<=cutoff))
            .Where(c=>db.CartItems.Any(i=>i.CartId==c.Id));
        if(term!="")carts=carts.Where(c=>db.Users.Any(u=>u.Id==c.UserId&&(u.FirstName+" "+u.LastName).ToUpper().Contains(term)));
        return Page(carts.OrderByDescending(c=>c.UpdatedAt??c.CreatedAt).ThenBy(c=>c.Id)
            .Select(c=>new AbandonedCartDto(c.Id,c.UserId,db.Users.Where(u=>u.Id==c.UserId).Select(u=>u.FirstName+" "+u.LastName).FirstOrDefault(),
                db.CartItems.Count(i=>i.CartId==c.Id),db.CartItems.Where(i=>i.CartId==c.Id).Sum(i=>i.Quantity),
                (from i in db.CartItems join v in db.ProductVariants on i.ProductVariantId equals v.Id where i.CartId==c.Id select (decimal?)(i.Quantity*v.SellingPrice)).Sum()??0m,
                c.UpdatedAt??c.CreatedAt,c.Status=="Active"?"Inactive 24h+":"Abandoned")),s,ct);
    }
}
