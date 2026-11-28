using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence;
public sealed class CatalogReader(ElvorysaDbContext db):ICatalogReader
{
    public async Task<IReadOnlyList<CategoryDto>> CategoriesAsync(CancellationToken ct)=>await db.Categories.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Name).Select(x=>new CategoryDto(x.Id,x.ParentId,x.Name,x.Slug)).ToListAsync(ct);
    public async Task<IReadOnlyList<BrandDto>> BrandsAsync(CancellationToken ct)=>await db.Brands.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Name).Select(x=>new BrandDto(x.Id,x.Name,x.Slug)).ToListAsync(ct);
    public async Task<PageResult<ProductDto>> ProductsAsync(ProductSearch search,CancellationToken ct)
    {
        var q=db.Products.AsNoTracking().Where(x=>x.Status==ProductStatus.Active&&x.Brand.IsActive&&x.Variants.Any(v=>v.IsActive));
        if(!string.IsNullOrWhiteSpace(search.Query)){var term="%"+search.Query.Trim().Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_")+"%";q=q.Where(x=>EF.Functions.ILike(x.Name,term,"\\")||EF.Functions.ILike(x.Brand.Name,term,"\\"));}
        var total=await q.CountAsync(ct);
        var items=await q.OrderBy(x=>x.Name).ThenBy(x=>x.Id).Skip((search.Page-1)*search.PageSize).Take(search.PageSize).Select(x=>new ProductDto(x.Id,x.Name,x.Slug,x.Brand.Name,x.Variants.Where(v=>v.IsActive).OrderBy(v=>v.Sku).Select(v=>new ProductVariantDto(v.Id,v.Sku,v.Mrp,v.SellingPrice,v.Inventory==null?0:v.Inventory.AvailableQuantity)).ToList())).ToListAsync(ct);
        return new(items,total,search.Page,search.PageSize);
    }
}
