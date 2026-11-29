using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Elvorysa.Domain.Catalog;
using Elvorysa.Domain.Shopping;
using Elvorysa.Persistence.Inventory;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence.Payments;

public sealed class ShoppingService(ElvorysaDbContext db,TimeProvider clock):IShoppingService
{
    private DateTimeOffset Now=>clock.GetUtcNow();
    private Task<Cart?> Active(Guid actor,CancellationToken ct)=>db.Carts.SingleOrDefaultAsync(x=>x.UserId==actor&&x.Status=="Active",ct);
    private async Task<CustomerCartDto> Read(Cart? cart,CancellationToken ct)
    {
        if(cart is null)return new(null,[],0);
        var items=await db.CartItems.AsNoTracking().Where(x=>x.CartId==cart.Id).OrderBy(x=>x.CreatedAt).ToListAsync(ct);
        var variantIds=items.Select(x=>x.ProductVariantId).ToArray();
        var variants=await db.ProductVariants.AsNoTracking().Include(x=>x.Product).ThenInclude(x=>x.Brand).Include(x=>x.Inventory)
            .Where(x=>variantIds.Contains(x.Id)&&x.IsActive&&x.Product.Status==ProductStatus.Active&&x.Product.Brand.IsActive).ToDictionaryAsync(x=>x.Id,ct);
        var productIds=variants.Values.Select(x=>x.ProductId).Distinct().ToArray();
        var validProducts=(await db.ProductCategories.AsNoTracking().Where(x=>productIds.Contains(x.ProductId)&&x.IsPrimary&&x.Category.IsActive).Select(x=>x.ProductId).ToListAsync(ct)).ToHashSet();
        var images=await db.ProductImages.AsNoTracking().Where(x=>productIds.Contains(x.ProductId)).OrderByDescending(x=>x.IsPrimary).ThenBy(x=>x.DisplayOrder).ToListAsync(ct);
        var result=new List<CartLineDto>();
        foreach(var item in items)
        {
            variants.TryGetValue(item.ProductVariantId,out var v);
            var valid=v is not null&&validProducts.Contains(v.ProductId);
            var image=v is null?null:images.FirstOrDefault(x=>x.ProductId==v.ProductId&&x.ProductVariantId==v.Id)?.ImageUrl??images.FirstOrDefault(x=>x.ProductId==v.ProductId&&x.ProductVariantId==null)?.ImageUrl;
            var available=valid?(v!.Inventory?.AvailableQuantity??0):0;
            result.Add(valid?new(item.ProductVariantId,v!.ProductId,v.Product.Name,v.Product.Slug,v.Sku,v.SellingPrice,item.Quantity,available,available>=item.Quantity,image,v.Product.Brand.Name):new(item.ProductVariantId,Guid.Empty,"Unavailable product","","",null,item.Quantity,0,false));
        }
        return new(cart.Id,result,result.Where(x=>x.IsAvailable).Sum(x=>x.UnitPrice!.Value*x.Quantity));
    }
    public async Task<CustomerCartDto> Cart(Guid actor,CancellationToken ct)=>await Read(await Active(actor,ct),ct);
    // Merge uses max(existing, guest) rather than addition, so retrying the
    // same guest bag cannot increment quantities twice. No guest prices are trusted.
    public async Task<GuestCartMergeResult> MergeGuest(Guid actor,MergeGuestCartRequest request,CancellationToken ct)
    {
        if(request.Items is null||request.Items.Length>50||request.Items.Any(x=>x is null||x.VariantId==Guid.Empty||x.Quantity is <1 or >20)||
            request.Items.Select(x=>x.VariantId).Distinct().Count()!=request.Items.Length)
            throw new GatewayConfigurationException("Invalid guest bag.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);await StockWriteLock.AcquireAsync(db,ct);
        var cart=await Active(actor,ct);
        var rows=cart is null?new List<CartItem>():await db.CartItems.Where(x=>x.CartId==cart.Id).ToListAsync(ct);
        var skipped=new List<Guid>();
        foreach(var input in request.Items.OrderBy(x=>x.VariantId))
        {
            var row=rows.SingleOrDefault(x=>x.ProductVariantId==input.VariantId);
            var quantity=Math.Max(row?.Quantity??0,input.Quantity);
            if(row is not null&&row.Quantity==quantity)continue;
            var variant=await db.ProductVariants.AsNoTracking().Include(x=>x.Product).ThenInclude(x=>x.Brand).Include(x=>x.Inventory)
                .SingleOrDefaultAsync(x=>x.Id==input.VariantId&&x.IsActive&&x.Product.Status==ProductStatus.Active&&x.Product.Brand.IsActive,ct);
            if(variant is null||variant.Inventory is null||variant.Inventory.AvailableQuantity<quantity||
                !await db.ProductCategories.AnyAsync(x=>x.ProductId==variant.ProductId&&x.IsPrimary&&x.Category.IsActive,ct)||
                await db.ProductBundles.AnyAsync(x=>x.ProductId==variant.ProductId,ct)||(row is null&&rows.Count>=50))
            {skipped.Add(input.VariantId);continue;}
            if(cart is null){cart=new Cart{UserId=actor,CreatedAt=Now};db.Carts.Add(cart);}
            if(row is null){row=new CartItem{CartId=cart.Id,ProductVariantId=input.VariantId,Quantity=quantity,CreatedAt=Now};rows.Add(row);db.CartItems.Add(row);}
            else{row.Quantity=quantity;row.UpdatedAt=Now;}
            cart.UpdatedAt=Now;
        }
        await db.SaveChangesAsync(ct);var result=await Read(cart,ct);await tx.CommitAsync(ct);
        return new(result,skipped.ToArray());
    }
    public async Task<CustomerCartDto> SetItem(Guid actor,Guid variantId,int quantity,CancellationToken ct)
    {
        if(variantId==Guid.Empty||quantity is <0 or >20)throw new GatewayConfigurationException("Quantity must be between 0 and 20.");
        await using var tx=await db.Database.BeginTransactionAsync(ct);await StockWriteLock.AcquireAsync(db,ct);
        var cart=await Active(actor,ct);
        if(quantity>0)
        {
            var v=await db.ProductVariants.AsNoTracking().Include(x=>x.Product).ThenInclude(x=>x.Brand).Include(x=>x.Inventory).SingleOrDefaultAsync(x=>x.Id==variantId&&x.IsActive&&x.Product.Status==ProductStatus.Active&&x.Product.Brand.IsActive,ct);
            if(v is null||v.Inventory is null||v.Inventory.AvailableQuantity<quantity||!await db.ProductCategories.AnyAsync(x=>x.ProductId==v.ProductId&&x.IsPrimary&&x.Category.IsActive,ct))throw new GatewayConfigurationException("Product or requested stock is unavailable.",409);
            if(cart is null){cart=new Elvorysa.Domain.Shopping.Cart{UserId=actor,CreatedAt=Now};db.Carts.Add(cart);}
        }
        if(cart is null){await tx.CommitAsync(ct);return new(null,[],0);}
        var row=await db.CartItems.SingleOrDefaultAsync(x=>x.CartId==cart.Id&&x.ProductVariantId==variantId,ct);
        if(quantity==0){if(row is not null)db.CartItems.Remove(row);}
        else if(row is null)
        {
            if(await db.CartItems.CountAsync(x=>x.CartId==cart.Id,ct)>=50)throw new GatewayConfigurationException("Maximum 50 SKUs per cart.");
            db.CartItems.Add(new CartItem{CartId=cart.Id,ProductVariantId=variantId,Quantity=quantity,CreatedAt=Now});
        }
        else{row.Quantity=quantity;row.UpdatedAt=Now;}
        cart.UpdatedAt=Now;await db.SaveChangesAsync(ct);var result=await Read(cart,ct);await tx.CommitAsync(ct);return result;
    }
    public async Task<IReadOnlyList<WishlistItemDto>> Wishlist(Guid actor,CancellationToken ct)
    {
        var list=await db.Wishlists.AsNoTracking().Where(x=>x.UserId==actor).OrderByDescending(x=>x.CreatedAt).ToListAsync(ct);
        var ids=list.Select(x=>x.ProductId).ToArray();
        var products=await db.Products.AsNoTracking().Where(x=>ids.Contains(x.Id)&&x.Status==ProductStatus.Active&&x.Brand.IsActive)
            .Select(x=>new {x.Id,x.Name,x.Slug,Brand=x.Brand.Name,
                Variants=x.Variants.Where(v=>v.IsActive).OrderBy(v=>v.Sku).Select(v=>new ProductVariantDto(v.Id,v.Sku,v.Mrp,v.SellingPrice,v.Inventory==null?0:v.Inventory.AvailableQuantity)).ToList(),
                Image=db.ProductImages.Where(i=>i.ProductId==x.Id&&i.ProductVariantId==null).OrderByDescending(i=>i.IsPrimary).ThenBy(i=>i.DisplayOrder).Select(i=>i.ImageUrl).FirstOrDefault(),
                Categories=x.Categories.Where(c=>c.Category.IsActive).Select(c=>c.CategoryId).ToList()}).ToDictionaryAsync(x=>x.Id,ct);
        return list.Select(w=>products.TryGetValue(w.ProductId,out var p)
            ? new WishlistItemDto(p.Id,p.Name,p.Slug,p.Brand,p.Variants.Any(v=>v.AvailableQuantity>0)&&p.Categories.Count>0,p.Image,p.Variants,p.Categories)
            : new WishlistItemDto(w.ProductId,"Unavailable product","","",false)).ToArray();
    }
    public async Task<IReadOnlyList<WishlistItemDto>> SetWish(Guid actor,Guid productId,bool add,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);await StockWriteLock.AcquireAsync(db,ct);
        var row=await db.Wishlists.SingleOrDefaultAsync(x=>x.UserId==actor&&x.ProductId==productId,ct);
        if(add&&row is null)
        {
            if(!await db.Products.AnyAsync(x=>x.Id==productId&&x.Status==ProductStatus.Active&&x.Brand.IsActive,ct))throw new GatewayConfigurationException("Product unavailable.",404);
            if(await db.Wishlists.CountAsync(x=>x.UserId==actor,ct)>=200)throw new GatewayConfigurationException("Maximum 200 wishlist products.");
            db.Wishlists.Add(new Elvorysa.Domain.Shopping.Wishlist{UserId=actor,ProductId=productId,CreatedAt=Now});
        }
        else if(!add&&row is not null)db.Wishlists.Remove(row);
        await db.SaveChangesAsync(ct);var result=await Wishlist(actor,ct);await tx.CommitAsync(ct);return result;
    }
}
