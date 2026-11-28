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
        var result=new List<CartLineDto>();
        foreach(var item in items)
        {
            var v=await db.ProductVariants.AsNoTracking().Include(x=>x.Product).ThenInclude(x=>x.Brand).Include(x=>x.Inventory).SingleOrDefaultAsync(x=>x.Id==item.ProductVariantId&&x.IsActive&&x.Product.Status==ProductStatus.Active&&x.Product.Brand.IsActive,ct);
            var valid=v is not null&&await db.ProductCategories.AnyAsync(x=>x.ProductId==v.ProductId&&x.IsPrimary&&x.Category.IsActive,ct);
            var available=valid?(v!.Inventory?.AvailableQuantity??0):0;
            result.Add(valid?new(item.ProductVariantId,v!.ProductId,v.Product.Name,v.Product.Slug,v.Sku,v.SellingPrice,item.Quantity,available,available>=item.Quantity):new(item.ProductVariantId,Guid.Empty,"Unavailable product","","",null,item.Quantity,0,false));
        }
        return new(cart.Id,result,result.Where(x=>x.IsAvailable).Sum(x=>x.UnitPrice!.Value*x.Quantity));
    }
    public async Task<CustomerCartDto> Cart(Guid actor,CancellationToken ct)=>await Read(await Active(actor,ct),ct);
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
        var result=new List<WishlistItemDto>();
        foreach(var wish in list)
        {
            var p=await db.Products.AsNoTracking().Include(x=>x.Brand).SingleOrDefaultAsync(x=>x.Id==wish.ProductId&&x.Status==ProductStatus.Active&&x.Brand.IsActive,ct);
            result.Add(p is null?new(wish.ProductId,"Unavailable product","","",false):new(p.Id,p.Name,p.Slug,p.Brand.Name,await db.ProductVariants.AnyAsync(x=>x.ProductId==p.Id&&x.IsActive&&x.Inventory!=null&&x.Inventory.AvailableQuantity>0,ct)));
        }
        return result;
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
