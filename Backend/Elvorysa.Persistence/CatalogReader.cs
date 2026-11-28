using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Elvorysa.Persistence;

public sealed class CatalogReader(ElvorysaDbContext db) : ICatalogReader
{
    public async Task<IReadOnlyList<CategoryDto>> CategoriesAsync(CancellationToken ct) =>
        await db.Categories.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name).Select(x => new CategoryDto(x.Id, x.ParentId, x.Name, x.Slug,x.ImageUrl)).ToListAsync(ct);
    public async Task<IReadOnlyList<BrandDto>> BrandsAsync(CancellationToken ct) =>
        await db.Brands.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Name).Select(x => new BrandDto(x.Id, x.Name, x.Slug)).ToListAsync(ct);
    public async Task<PageResult<ProductDto>> ProductsAsync(ProductSearch search, CancellationToken ct)
    {
        var q = db.Products.AsNoTracking().Where(x => x.Status == ProductStatus.Active && x.Brand.IsActive);
        if (search.BrandId is Guid brand) q = q.Where(x => x.BrandId == brand);
        if (search.CategoryId is Guid category)
        {
            var all = await db.Categories.AsNoTracking().Where(x => x.IsActive).Select(x => new { x.Id, x.ParentId }).ToListAsync(ct);
            var ids = new HashSet<Guid>();
            var queue = new Queue<Guid>();
            if (all.Any(x => x.Id == category)) { ids.Add(category); queue.Enqueue(category); }
            while (queue.TryDequeue(out var next))
                foreach (var child in all.Where(x => x.ParentId == next))
                    if (ids.Add(child.Id)) queue.Enqueue(child.Id);
            q = q.Where(x => x.Categories.Any(c => ids.Contains(c.CategoryId)));
        }
        var min = search.MinPrice ?? 0;
        var max = search.MaxPrice ?? 9999999999999999.99m;
        q = q.Where(x => x.Variants.Any(v => v.IsActive && v.SellingPrice >= min && v.SellingPrice <= max));
        if (!string.IsNullOrWhiteSpace(search.Query))
        {
            var term = "%" + search.Query.Trim().Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_") + "%";
            q = q.Where(x => EF.Functions.ILike(x.Name, term, "\\") || EF.Functions.ILike(x.Brand.Name, term, "\\") ||
                x.Variants.Any(v => v.IsActive && v.SellingPrice >= min && v.SellingPrice <= max && EF.Functions.ILike(v.Sku, term, "\\")));
        }
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Name).ThenBy(x => x.Id).Skip((search.Page - 1) * search.PageSize).Take(search.PageSize)
            .Select(x => new ProductDto(x.Id, x.Name, x.Slug, x.Brand.Name,
                x.Variants.Where(v => v.IsActive && v.SellingPrice >= min && v.SellingPrice <= max).OrderBy(v => v.Sku).Select(v => new ProductVariantDto(v.Id, v.Sku, v.Mrp, v.SellingPrice, v.Inventory == null ? 0 : v.Inventory.AvailableQuantity)).ToList(),
                db.ProductImages.Where(i => i.ProductId == x.Id && i.ProductVariantId == null).OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).Select(i => i.ImageUrl).FirstOrDefault())).ToListAsync(ct);
        return new(items, total, search.Page, search.PageSize);
    }
}
