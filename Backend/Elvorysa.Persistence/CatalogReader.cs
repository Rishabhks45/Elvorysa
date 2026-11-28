using System.Globalization;
using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace Elvorysa.Persistence;

public sealed class CatalogReader(ElvorysaDbContext db) : ICatalogReader
{
    public async Task<IReadOnlyList<CategoryDto>> CategoriesAsync(CancellationToken ct) =>
        await db.Categories.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name).Select(x => new CategoryDto(x.Id,x.ParentId,x.Name,x.Slug,x.ImageUrl)).ToListAsync(ct);
    public async Task<IReadOnlyList<BrandDto>> BrandsAsync(CancellationToken ct) =>
        await db.Brands.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.Name).Select(x=>new BrandDto(x.Id,x.Name,x.Slug)).ToListAsync(ct);

    private sealed record FilterScope(Guid[] CategoryIds,Dictionary<Guid,Dictionary<Guid,CategoryAttribute>> Mappings);
    private async Task<FilterScope> Scope(Guid? categoryId,CancellationToken ct)
    {
        var categories=await db.Categories.AsNoTracking().Where(x=>x.IsActive).ToDictionaryAsync(x=>x.Id,ct);
        var valid=new Dictionary<Guid,Guid[]>();
        foreach(var id in categories.Keys)
        {
            var chain=new List<Guid>();Guid? current=id;
            while(current is Guid key&&categories.TryGetValue(key,out var c)&&!chain.Contains(key)){chain.Add(key);current=c.ParentId;}
            if(current is null)valid[id]=chain.ToArray();
        }
        var ids=valid.Where(x=>categoryId is null||x.Value.Contains(categoryId.Value)).Select(x=>x.Key).ToArray();
        var maps=await db.CategoryAttributes.AsNoTracking().ToListAsync(ct);
        var lookup=maps.ToLookup(x=>x.CategoryId);
        var effective=ids.ToDictionary(id=>id,id=>valid[id].SelectMany(c=>lookup[c]).GroupBy(x=>x.AttributeId).Select(g=>g.First()).Where(x=>x.IsFilterable).ToDictionary(x=>x.AttributeId));
        return new(ids,effective);
    }
    private IQueryable<Product> ActiveProducts()=>db.Products.AsNoTracking().Where(x=>x.Status==ProductStatus.Active&&x.Brand.IsActive&&x.Categories.Any(c=>c.IsPrimary&&c.Category.IsActive));
    private static string Key(Guid id,string kind,string value)=>id.ToString("D")+":"+kind+":"+value;

    public async Task<CatalogFilterMetadata> FiltersAsync(Guid? categoryId,CancellationToken ct)
    {
        var scope=await Scope(categoryId,ct);
        var ids=scope.CategoryIds;
        var products=ActiveProducts().Where(x=>x.Categories.Any(c=>c.IsPrimary&&ids.Contains(c.CategoryId)));
        var max=await products.SelectMany(x=>x.Variants.Where(v=>v.IsActive)).MaxAsync(v=>(decimal?)v.SellingPrice,ct)??0m;
        var attributeIds=scope.Mappings.Values.SelectMany(m=>m.Keys).Distinct().ToArray();
        var attrs=await db.Attributes.AsNoTracking().Where(x=>x.IsActive&&attributeIds.Contains(x.Id)).OrderBy(x=>x.Name).ToListAsync(ct);
        var values=await db.AttributeValues.AsNoTracking().Where(x=>x.IsActive&&attributeIds.Contains(x.AttributeId)).ToDictionaryAsync(x=>x.Id,ct);
        var primary=db.ProductCategories.AsNoTracking().Where(x=>x.IsPrimary&&ids.Contains(x.CategoryId));
        var specs=await (from a in db.ProductAttributes.AsNoTracking()
                         join p in products on a.ProductId equals p.Id
                         join c in primary on p.Id equals c.ProductId
                         where attributeIds.Contains(a.AttributeId)
                         select new {c.CategoryId,a.AttributeId,a.AttributeValueId,a.TextValue,a.NumberValue,a.BooleanValue}).Distinct().ToListAsync(ct);
        var options=await (from a in db.ProductVariantAttributes.AsNoTracking()
                           join v in db.ProductVariants.AsNoTracking().Where(x=>x.IsActive) on a.ProductVariantId equals v.Id
                           join p in products on v.ProductId equals p.Id
                           join c in primary on p.Id equals c.ProductId
                           where attributeIds.Contains(a.AttributeId)
                           select new {c.CategoryId,a.AttributeId,a.AttributeValueId}).Distinct().ToListAsync(ct);
        var result=new List<CatalogFilterGroup>();
        foreach(var a in attrs)
        {
            var items=new Dictionary<string,string>();
            foreach(var x in specs.Where(x=>x.AttributeId==a.Id&&scope.Mappings[x.CategoryId].TryGetValue(a.Id,out var m)&&!m.IsVariantAxis))
            {
                if(x.AttributeValueId is Guid value&&values.TryGetValue(value,out var v)&&v.AttributeId==a.Id)items[Key(a.Id,"v",value.ToString("D"))]=v.Value;
                else if(x.NumberValue is decimal n)items[Key(a.Id,"n",n.ToString("G29",CultureInfo.InvariantCulture))]=n.ToString("G29",CultureInfo.InvariantCulture)+(string.IsNullOrWhiteSpace(a.Unit)?"":" "+a.Unit);
                else if(x.BooleanValue is bool flag)items[Key(a.Id,"b",flag?"1":"0")]=flag?"Yes":"No";
                else if(x.TextValue is {Length:>0 and <=200} t)items[Key(a.Id,"t",t)]=t;
            }
            foreach(var x in options.Where(x=>x.AttributeId==a.Id&&scope.Mappings[x.CategoryId].TryGetValue(a.Id,out var m)&&m.IsVariantAxis))
                if(values.TryGetValue(x.AttributeValueId,out var v)&&v.AttributeId==a.Id)items[Key(a.Id,"v",v.Id.ToString("D"))]=v.Value;
            if(items.Count>0)result.Add(new(a.Id,a.Name,items.OrderBy(x=>x.Value).ThenBy(x=>x.Key).Take(100).Select(x=>new CatalogFilterOption(x.Key,x.Value)).ToArray()));
        }
        return new(max,result);
    }
    public async Task<PageResult<ProductDto>> ProductsAsync(ProductSearch search,CancellationToken ct)
    {
        var q=ActiveProducts();
        if(search.BrandId is Guid brand)q=q.Where(x=>x.BrandId==brand);
        var filters=search.Filters??[];
        FilterScope? scope=null;
        if(search.CategoryId.HasValue||filters.Count>0)
        {
            scope=await Scope(search.CategoryId,ct);
            if(search.CategoryId.HasValue){var ids=scope.CategoryIds;q=q.Where(x=>x.Categories.Any(c=>ids.Contains(c.CategoryId)));}
        }
        var min=search.MinPrice??0;
        var max=search.MaxPrice??9999999999999999.99m;
        var variants=db.ProductVariants.AsNoTracking().Where(v=>v.IsActive&&v.SellingPrice>=min&&v.SellingPrice<=max);
        var used=new HashSet<Guid>();
        foreach(var token in filters)
        {
            var parts=token.Split(':',3);
            if(parts.Length!=3||!Guid.TryParse(parts[0],out var attr)||!used.Add(attr)||parts[2].Length==0||!await db.Attributes.AnyAsync(x=>x.Id==attr&&x.IsActive,ct))
                throw new CatalogException("Invalid attribute filter.");
            var specIds=scope!.Mappings.Where(x=>x.Value.TryGetValue(attr,out var m)&&!m.IsVariantAxis).Select(x=>x.Key).ToArray();
            var axisIds=scope.Mappings.Where(x=>x.Value.TryGetValue(attr,out var m)&&m.IsVariantAxis).Select(x=>x.Key).ToArray();
            var spec=db.ProductAttributes.AsNoTracking().Where(x=>x.AttributeId==attr);
            switch(parts[1])
            {
                case "v":
                    if(!Guid.TryParse(parts[2],out var value)||!await db.AttributeValues.AnyAsync(x=>x.Id==value&&x.AttributeId==attr&&x.IsActive,ct))throw new CatalogException("Invalid attribute option.");
                    variants=variants.Where(v=>(v.Product.Categories.Any(c=>c.IsPrimary&&specIds.Contains(c.CategoryId))&&spec.Any(x=>x.ProductId==v.ProductId&&x.AttributeValueId==value))||(v.Product.Categories.Any(c=>c.IsPrimary&&axisIds.Contains(c.CategoryId))&&db.ProductVariantAttributes.Any(x=>x.ProductVariantId==v.Id&&x.AttributeId==attr&&x.AttributeValueId==value)));
                    continue;
                case "n":
                    if(!decimal.TryParse(parts[2],NumberStyles.Number,CultureInfo.InvariantCulture,out var number))throw new CatalogException("Invalid numeric filter.");
                    spec=spec.Where(x=>x.NumberValue==number);break;
                case "b":
                    if(parts[2] is not ("0" or "1"))throw new CatalogException("Invalid boolean filter.");
                    var flag=parts[2]=="1";spec=spec.Where(x=>x.BooleanValue==flag);break;
                case "t":
                    var text=parts[2];if(text.Length>200)throw new CatalogException("Invalid text filter.");
                    spec=spec.Where(x=>x.TextValue==text);break;
                default:throw new CatalogException("Invalid filter type.");
            }
            variants=variants.Where(v=>v.Product.Categories.Any(c=>c.IsPrimary&&specIds.Contains(c.CategoryId))&&spec.Any(x=>x.ProductId==v.ProductId));
        }
        q=q.Where(x=>variants.Any(v=>v.ProductId==x.Id));
        if(!string.IsNullOrWhiteSpace(search.Query))
        {
            var term="%"+search.Query.Trim().Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_")+"%";
            q=q.Where(x=>EF.Functions.ILike(x.Name,term,"\\")||EF.Functions.ILike(x.Brand.Name,term,"\\")||variants.Any(v=>v.ProductId==x.Id&&EF.Functions.ILike(v.Sku,term,"\\")));
        }
        var total=await q.CountAsync(ct);
        var ordered=search.Sort switch
        {
            "low"=>q.OrderBy(x=>variants.Where(v=>v.ProductId==x.Id).Min(v=>v.SellingPrice)).ThenBy(x=>x.Id),
            "high"=>q.OrderByDescending(x=>variants.Where(v=>v.ProductId==x.Id).Min(v=>v.SellingPrice)).ThenBy(x=>x.Id),
            "newest"=>q.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id),
            _=>q.OrderBy(x=>x.Name).ThenBy(x=>x.Id)
        };
        var items=await ordered.Skip((search.Page-1)*search.PageSize).Take(search.PageSize)
            .Select(x=>new ProductDto(x.Id,x.Name,x.Slug,x.Brand.Name,
                variants.Where(v=>v.ProductId==x.Id).OrderBy(v=>v.Sku).Select(v=>new ProductVariantDto(v.Id,v.Sku,v.Mrp,v.SellingPrice,v.Inventory==null?0:v.Inventory.AvailableQuantity)).ToList(),
                db.ProductImages.Where(i=>i.ProductId==x.Id&&i.ProductVariantId==null).OrderByDescending(i=>i.IsPrimary).ThenBy(i=>i.DisplayOrder).Select(i=>i.ImageUrl).FirstOrDefault())).ToListAsync(ct);
        return new(items,total,search.Page,search.PageSize);
    }
}
