using Elvorysa.Application.Content;
using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Domain.Content;
using Elvorysa.Domain.Marketing;
using Elvorysa.Domain.Catalog;
using Elvorysa.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Elvorysa.Persistence.Content;

public sealed class CmsService(ElvorysaDbContext db, ICmsImageStore images, TimeProvider clock, ICatalogReader catalog) : ICmsService
{
    private DateTimeOffset Now => clock.GetUtcNow();
    private static CatalogException Missing() => new("CMS record not found.",404);
    private async Task<IDbContextTransaction> Lock(CancellationToken ct)
    {
        var tx=await db.Database.BeginTransactionAsync(ct);
        try { await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(721948563)",ct); return tx; }
        catch { await tx.DisposeAsync(); throw; }
    }
    private void Audit(Guid actor,Guid id,string entity,string action)=>db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityId=id,EntityName=entity,Action=action,CreatedAt=Now});
    private static string? Clean(string? value)=>string.IsNullOrWhiteSpace(value)?null:value.Trim();
    private static async Task<PageResult<T>> Page<T>(IQueryable<T> query,CmsSearch search,CancellationToken ct)
    {
        var count=await query.CountAsync(ct);
        return new(await query.Skip((search.Page-1)*search.PageSize).Take(search.PageSize).ToListAsync(ct),count,search.Page,search.PageSize);
    }
    private static CmsBannerDto BannerDto(Banner b)=>new(b.Id,b.Title,b.Subtitle,b.DesktopImageUrl,b.MobileImageUrl,b.RedirectUrl,b.StartsAt,b.ExpiresAt,b.IsActive);
    private async Task EnsureImage(string? url, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;
        var allowed = await db.MediaFiles.AnyAsync(x => x.Url == url, ct)
            || await db.ProductImages.AnyAsync(x => x.ImageUrl == url, ct);
        if (!allowed)
            throw new CatalogException("Choose an image from the media library or product gallery.");
    }
    public Task<PageResult<CmsMediaDto>> Media(CmsSearch s, CancellationToken ct)
    {
        var q = db.MediaFiles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(s.Query))
        {
            var term = s.Query.Trim().ToUpperInvariant();
            q = q.Where(x => x.Name.ToUpper().Contains(term));
        }
        return Page(q.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id).Select(x => new CmsMediaDto(x.Id, x.Name, x.Url, x.SizeBytes, x.CreatedAt)), s, ct);
    }
    public Task<PageResult<CmsMediaDto>> ProductGallery(CmsSearch s, CancellationToken ct)
    {
        var q = from i in db.ProductImages.AsNoTracking()
                join p in db.Products.AsNoTracking() on i.ProductId equals p.Id
                select new { i.Id, p.Name, i.AltText, i.ImageUrl, i.IsPrimary, i.DisplayOrder, i.CreatedAt };
        if (!string.IsNullOrWhiteSpace(s.Query))
        {
            var term = s.Query.Trim().ToUpperInvariant();
            q = q.Where(x => x.Name.ToUpper().Contains(term) || (x.AltText != null && x.AltText.ToUpper().Contains(term)));
        }
        var ordered = q
            .OrderByDescending(x => x.IsPrimary)
            .ThenBy(x => x.Name)
            .ThenBy(x => x.DisplayOrder)
            .ThenBy(x => x.Id)
            .Select(x => new CmsMediaDto(
                x.Id,
                string.IsNullOrWhiteSpace(x.AltText) || x.AltText == x.Name ? x.Name : x.Name + " — " + x.AltText,
                x.ImageUrl,
                0,
                x.CreatedAt));
        return Page(ordered, s, ct);
    }
    public async Task<CmsMediaDto> Upload(CmsMediaUpload input, Guid actor, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var saved = await images.SaveAsync(id, input.Content, ct);
        var row = new MediaFile
        {
            Id = id,
            Name = input.Name.Trim(),
            ContentType = saved.ContentType,
            Url = "/uploads/cms/" + id.ToString("N") + saved.Extension,
            SizeBytes = saved.SizeBytes,
            UploadedBy = actor,
            CreatedAt = Now
        };
        db.MediaFiles.Add(row);
        Audit(actor, row.Id, "MediaFile", "MediaUploaded");
        await db.SaveChangesAsync(ct);
        return new(row.Id, row.Name, row.Url, row.SizeBytes, row.CreatedAt);
    }
    private IQueryable<Banner> VisibleBanners(DateTimeOffset now)=>db.Banners.AsNoTracking().Where(x=>x.IsActive&&(!x.StartsAt.HasValue||x.StartsAt<=now)&&(!x.ExpiresAt.HasValue||x.ExpiresAt>now));
    public Task<PageResult<CmsBannerDto>> Banners(CmsSearch s,CancellationToken ct)
    {
        var q=db.Banners.AsNoTracking();
        if(!string.IsNullOrWhiteSpace(s.Query)){var term=s.Query.Trim().ToUpperInvariant();q=q.Where(x=>x.Title.ToUpper().Contains(term));}
        return Page(q.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Select(x=>new CmsBannerDto(x.Id,x.Title,x.Subtitle,x.DesktopImageUrl,x.MobileImageUrl,x.RedirectUrl,x.StartsAt,x.ExpiresAt,x.IsActive)),s,ct);
    }
    public async Task<CmsBannerDto> SaveBanner(Guid? id,CmsBannerInput input,Guid actor,CancellationToken ct)
    {
        await using var tx=await Lock(ct);
        await EnsureImage(input.DesktopImageUrl,ct);await EnsureImage(input.MobileImageUrl,ct);
        var row=id.HasValue?await db.Banners.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing():new Banner{CreatedBy=actor,CreatedAt=Now};
        if(!id.HasValue)db.Banners.Add(row);
        row.Title=input.Title.Trim();row.Subtitle=Clean(input.Subtitle);row.DesktopImageUrl=input.DesktopImageUrl;
        row.MobileImageUrl=Clean(input.MobileImageUrl);row.RedirectUrl=Clean(input.RedirectUrl);
        row.StartsAt=input.StartsAt?.ToUniversalTime();row.ExpiresAt=input.ExpiresAt?.ToUniversalTime();row.IsActive=input.IsActive;row.UpdatedAt=Now;row.UpdatedBy=actor;
        Audit(actor,row.Id,"Banner",id.HasValue?"BannerUpdated":"BannerCreated");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return BannerDto(row);
    }
    public async Task<PageResult<CmsCollectionDto>> Collections(CmsSearch s,CancellationToken ct)
    {
        var q=db.Collections.AsNoTracking();
        if(!string.IsNullOrWhiteSpace(s.Query)){var term=s.Query.Trim().ToUpperInvariant();q=q.Where(x=>x.Name.ToUpper().Contains(term)||x.Slug.ToUpper().Contains(term));}
        return await Page(q.OrderBy(x=>x.DisplayOrder).ThenBy(x=>x.Id).Select(x=>new CmsCollectionDto(x.Id,x.Name,x.Slug,x.Description,x.ImageUrl,x.DisplayOrder,x.IsActive,db.CollectionProducts.Where(y=>y.CollectionId==x.Id).OrderBy(y=>y.DisplayOrder).ThenBy(y=>y.Id).Select(y=>y.ProductId).ToArray())),s,ct);
    }
    public async Task<CmsCollectionDto> SaveCollection(Guid? id,CmsCollectionInput input,Guid actor,CancellationToken ct)
    {
        await using var tx=await Lock(ct);
        await EnsureImage(input.ImageUrl,ct);
        if(await db.Collections.IgnoreQueryFilters().AnyAsync(x=>x.Slug==input.Slug&&x.Id!=id,ct))throw new CatalogException("Collection slug already exists.",409);
        if(await db.Products.CountAsync(x=>input.ProductIds.Contains(x.Id),ct)!=input.ProductIds.Length)throw new CatalogException("One or more products no longer exist.");
        var row=id.HasValue?await db.Collections.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing():new Collection{CreatedBy=actor,CreatedAt=Now};
        if(!id.HasValue)db.Collections.Add(row);
        row.Name=input.Name.Trim();row.Slug=input.Slug;row.Description=Clean(input.Description);row.ImageUrl=Clean(input.ImageUrl);
        row.DisplayOrder=input.DisplayOrder;row.IsActive=input.IsActive;row.UpdatedAt=Now;row.UpdatedBy=actor;
        var existing=await db.CollectionProducts.IgnoreQueryFilters().Where(x=>x.CollectionId==row.Id).ToListAsync(ct);
        foreach(var x in existing){x.IsDeleted=!input.ProductIds.Contains(x.ProductId);x.UpdatedAt=Now;}
        for(int i=0;i<input.ProductIds.Length;i++)
        {
            var key=input.ProductIds[i];var item=existing.FirstOrDefault(x=>x.ProductId==key);
            if(item is null){item=new CollectionProduct{CollectionId=row.Id,ProductId=key,CreatedAt=Now};db.CollectionProducts.Add(item);}
            item.IsDeleted=false;item.DisplayOrder=i;
        }
        Audit(actor,row.Id,"Collection",id.HasValue?"CollectionUpdated":"CollectionCreated");
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        return new(row.Id,row.Name,row.Slug,row.Description,row.ImageUrl,row.DisplayOrder,row.IsActive,input.ProductIds);
    }
    public Task<PageResult<CmsSectionDto>> Sections(CmsSearch s,CancellationToken ct)
    {
        var q=db.HomepageSections.AsNoTracking();
        if(!string.IsNullOrWhiteSpace(s.Query)){var term=s.Query.Trim().ToUpperInvariant();q=q.Where(x=>x.Title.ToUpper().Contains(term)||x.Type.ToUpper().Contains(term));}
        return Page(q.OrderBy(x=>x.DisplayOrder).ThenBy(x=>x.Id).Select(x=>new CmsSectionDto(x.Id,x.Type,x.Title,x.Subtitle,x.DisplayOrder,x.IsActive,db.HomepageSectionItems.Where(y=>y.HomepageSectionId==x.Id).OrderBy(y=>y.DisplayOrder).ThenBy(y=>y.Id).Select(y=>(y.ProductId??y.CategoryId??y.BrandId??y.CollectionId??y.BannerId)!.Value).ToArray())),s,ct);
    }
    private IQueryable<CmsOption> OptionQuery(string kind,string term,int skip,int take)=>kind switch
    {
        "products"=>db.Products.AsNoTracking().Where(x=>(term==""||x.Name.ToUpper().Contains(term)))
            .OrderBy(x=>x.Name).ThenBy(x=>x.Id).Skip(skip).Take(take).Select(x=>new CmsOption(x.Id,x.Name,
            db.ProductImages.Where(i=>i.ProductId==x.Id).OrderBy(i=>i.ProductVariantId!=null)
            .ThenByDescending(i=>i.IsPrimary).ThenBy(i=>i.DisplayOrder).ThenBy(i=>i.Id).Select(i=>i.ImageUrl).FirstOrDefault(),x.Slug)),
        "categories"=>db.Categories.AsNoTracking().Where(x=>(term==""||x.Name.ToUpper().Contains(term))).OrderBy(x=>x.Name).ThenBy(x=>x.Id).Skip(skip).Take(take).Select(x=>new CmsOption(x.Id,x.Name,x.ImageUrl,x.Slug)),
        "brands"=>db.Brands.AsNoTracking().Where(x=>(term==""||x.Name.ToUpper().Contains(term))).OrderBy(x=>x.Name).ThenBy(x=>x.Id).Skip(skip).Take(take).Select(x=>new CmsOption(x.Id,x.Name,x.LogoUrl,x.Slug)),
        "collections"=>db.Collections.AsNoTracking().Where(x=>(term==""||x.Name.ToUpper().Contains(term))).OrderBy(x=>x.Name).ThenBy(x=>x.Id).Skip(skip).Take(take).Select(x=>new CmsOption(x.Id,x.Name,x.ImageUrl,x.Slug)),
        "hero"=>db.Banners.AsNoTracking().Where(x=>(term==""||x.Title.ToUpper().Contains(term))).OrderBy(x=>x.Title).ThenBy(x=>x.Id).Skip(skip).Take(take).Select(x=>new CmsOption(x.Id,x.Title,x.DesktopImageUrl,null)),
        _=>throw new CatalogException("Unsupported CMS section type.")
    };
    public async Task<PageResult<CmsOption>> Options(string kind,CmsSearch s,CancellationToken ct)
    {
        var term=s.Query?.Trim().ToUpperInvariant()??"";
        var count=kind switch
        {
            "products"=>await db.Products.CountAsync(x=>term==""||x.Name.ToUpper().Contains(term),ct),
            "categories"=>await db.Categories.CountAsync(x=>term==""||x.Name.ToUpper().Contains(term),ct),
            "brands"=>await db.Brands.CountAsync(x=>term==""||x.Name.ToUpper().Contains(term),ct),
            "collections"=>await db.Collections.CountAsync(x=>term==""||x.Name.ToUpper().Contains(term),ct),
            "hero"=>await db.Banners.CountAsync(x=>term==""||x.Title.ToUpper().Contains(term),ct),
            _=>throw new CatalogException("Unsupported CMS section type.")
        };
        return new(await OptionQuery(kind,term,(s.Page-1)*s.PageSize,s.PageSize).ToListAsync(ct),count,s.Page,s.PageSize);
    }
    public async Task<CmsOption[]> SelectedOptions(string kind,Guid[] ids,CancellationToken ct)
    {
        if(!CmsRules.Items(ids,100))throw new CatalogException("Select up to 100 distinct items.");
        if(ids.Length==0)return [];
        var items=kind switch
        {
            "products"=>await db.Products.AsNoTracking().Where(x=>ids.Contains(x.Id)).Select(x=>new CmsOption(x.Id,x.Name,
                db.ProductImages.Where(i=>i.ProductId==x.Id).OrderBy(i=>i.ProductVariantId!=null)
                    .ThenByDescending(i=>i.IsPrimary).ThenBy(i=>i.DisplayOrder).ThenBy(i=>i.Id)
                    .Select(i=>i.ImageUrl).FirstOrDefault(),x.Slug)).ToListAsync(ct),
            "categories"=>await db.Categories.AsNoTracking().Where(x=>ids.Contains(x.Id))
                .Select(x=>new CmsOption(x.Id,x.Name,x.ImageUrl,x.Slug)).ToListAsync(ct),
            "brands"=>await db.Brands.AsNoTracking().Where(x=>ids.Contains(x.Id))
                .Select(x=>new CmsOption(x.Id,x.Name,x.LogoUrl,x.Slug)).ToListAsync(ct),
            "collections"=>await db.Collections.AsNoTracking().Where(x=>ids.Contains(x.Id))
                .Select(x=>new CmsOption(x.Id,x.Name,x.ImageUrl,x.Slug)).ToListAsync(ct),
            "hero"=>await db.Banners.AsNoTracking().Where(x=>ids.Contains(x.Id))
                .Select(x=>new CmsOption(x.Id,x.Title,x.DesktopImageUrl,null)).ToListAsync(ct),
            _=>throw new CatalogException("Unsupported CMS section type.")
        };
        return items.OrderBy(x=>Array.IndexOf(ids,x.Id)).ToArray();
    }
    private IQueryable<Guid> OptionIds(string kind)=>kind switch
    {
        "products"=>db.Products.Select(x=>x.Id),
        "categories"=>db.Categories.Select(x=>x.Id),
        "brands"=>db.Brands.Select(x=>x.Id),
        "collections"=>db.Collections.Select(x=>x.Id),
        "hero"=>db.Banners.Select(x=>x.Id),
        _=>throw new CatalogException("Unsupported CMS section type.")
    };
    public async Task<CmsSectionDto> SaveSection(Guid? id,CmsSectionInput input,Guid actor,CancellationToken ct)
    {
        await using var tx=await Lock(ct);
        if(await OptionIds(input.Type).CountAsync(x=>input.ItemIds.Contains(x),ct)!=input.ItemIds.Length)throw new CatalogException("One or more section items no longer exist.");
        if(input.IsActive&&input.Type=="hero"&&await db.HomepageSections.AnyAsync(x=>x.Type=="hero"&&x.IsActive&&x.Id!=id,ct))throw new CatalogException("Only one hero section can be active.",409);
        if(!id.HasValue&&await db.HomepageSections.CountAsync(ct)>=100)throw new CatalogException("Maximum 100 homepage sections.");
        var row=id.HasValue?await db.HomepageSections.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing():new HomepageSection{CreatedBy=actor,CreatedAt=Now};
        if(!id.HasValue)db.HomepageSections.Add(row);
        row.Type=input.Type;row.Title=input.Title.Trim();row.Subtitle=Clean(input.Subtitle);row.DisplayOrder=input.DisplayOrder;row.IsActive=input.IsActive;row.UpdatedBy=actor;row.UpdatedAt=Now;
        var existing=await db.HomepageSectionItems.Where(x=>x.HomepageSectionId==row.Id).ToListAsync(ct);
        foreach(var old in existing){old.IsDeleted=true;old.UpdatedAt=Now;}
        for(int i=0;i<input.ItemIds.Length;i++)
        {
            var key=input.ItemIds[i];var item=new HomepageSectionItem{HomepageSectionId=row.Id,DisplayOrder=i,CreatedAt=Now};
            switch(input.Type){case "products":item.ProductId=key;break;case "categories":item.CategoryId=key;break;case "brands":item.BrandId=key;break;case "collections":item.CollectionId=key;break;case "hero":item.BannerId=key;break;}
            db.HomepageSectionItems.Add(item);
        }
        Audit(actor,row.Id,"HomepageSection",id.HasValue?"SectionUpdated":"SectionCreated");await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
        return new(row.Id,row.Type,row.Title,row.Subtitle,row.DisplayOrder,row.IsActive,input.ItemIds);
    }
    public async Task Delete(string kind,Guid id,Guid actor,CancellationToken ct)
    {
        await using var tx=await Lock(ct);
        switch(kind)
        {
            case "media":
                var m=await db.MediaFiles.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();
                if(await db.Banners.AnyAsync(x=>x.DesktopImageUrl==m.Url||x.MobileImageUrl==m.Url,ct)||await db.Collections.AnyAsync(x=>x.ImageUrl==m.Url,ct)||await db.ProductImages.AnyAsync(x=>x.ImageUrl==m.Url,ct)||await db.Categories.AnyAsync(x=>x.ImageUrl==m.Url,ct)||await db.Brands.AnyAsync(x=>x.LogoUrl==m.Url,ct))throw new CatalogException("Remove references to this image first.",409);
                m.IsDeleted=true;m.UpdatedAt=Now;break;
            case "banners":
                var b=await db.Banners.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();b.IsDeleted=true;b.IsActive=false;b.UpdatedAt=Now;b.UpdatedBy=actor;break;
            case "collections":
                var c=await db.Collections.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();c.IsDeleted=true;c.IsActive=false;c.UpdatedAt=Now;c.UpdatedBy=actor;break;
            case "sections":
                var s=await db.HomepageSections.SingleOrDefaultAsync(x=>x.Id==id,ct)??throw Missing();s.IsDeleted=true;s.IsActive=false;s.UpdatedAt=Now;s.UpdatedBy=actor;break;
            default:throw new CatalogException("Unknown CMS module.");
        }
        Audit(actor,id,kind,"CmsArchived");await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }
    private async Task<ProductDto[]> Products(Guid[] ids,CancellationToken ct)
    {
        var variants=db.ProductVariants.AsNoTracking().Where(v=>v.IsActive);
        var rows=await db.Products.AsNoTracking().Where(x=>ids.Contains(x.Id)&&x.Status==ProductStatus.Active&&x.Brand.IsActive&&x.Categories.Any(c=>c.IsPrimary&&c.Category.IsActive)&&variants.Any(v=>v.ProductId==x.Id))
            .Select(x=>new ProductDto(x.Id,x.Name,x.Slug,x.Brand.Name,variants.Where(v=>v.ProductId==x.Id).OrderBy(v=>v.Sku).Select(v=>new ProductVariantDto(v.Id,v.Sku,v.Mrp,v.SellingPrice,v.Inventory==null?0:v.Inventory.AvailableQuantity)).ToList(),db.ProductImages.Where(i=>i.ProductId==x.Id&&i.ProductVariantId==null).OrderByDescending(i=>i.IsPrimary).ThenBy(i=>i.DisplayOrder).Select(i=>i.ImageUrl).FirstOrDefault())).ToListAsync(ct);
        return rows.OrderBy(x=>Array.IndexOf(ids,x.Id)).ToArray();
    }
    public Task<PageResult<CmsOption>> PublicCollections(CmsSearch s,CancellationToken ct)
    {
        var q=db.Collections.AsNoTracking().Where(x=>x.IsActive);
        if(!string.IsNullOrWhiteSpace(s.Query)){var term=s.Query.Trim().ToUpperInvariant();q=q.Where(x=>x.Name.ToUpper().Contains(term));}
        return Page(q.OrderBy(x=>x.DisplayOrder).ThenBy(x=>x.Id).Select(x=>new CmsOption(x.Id,x.Name,x.ImageUrl,x.Slug)),s,ct);
    }
    public async Task<CmsPublicCollection> PublicCollection(string slug,CancellationToken ct)
    {
        var row=await db.Collections.AsNoTracking().SingleOrDefaultAsync(x=>x.IsActive&&x.Slug==slug,ct)??throw Missing();
        var ids=await db.CollectionProducts.AsNoTracking().Where(x=>x.CollectionId==row.Id).OrderBy(x=>x.DisplayOrder).ThenBy(x=>x.Id).Select(x=>x.ProductId).Take(100).ToArrayAsync(ct);
        return new(row.Name,row.Slug,row.Description,row.ImageUrl,await Products(ids,ct));
    }
    public async Task<CmsHomepage> Homepage(CancellationToken ct)
    {
        var sections=await db.HomepageSections.AsNoTracking().Where(x=>x.IsActive).OrderBy(x=>x.DisplayOrder).ThenBy(x=>x.Id).Take(100).ToListAsync(ct);
        var result=new List<CmsPublicSection>();var now=Now;
        foreach(var s in sections)
        {
            var kind=CmsSectionTypes.Normalize(s.Type);
            var ids=await db.HomepageSectionItems.AsNoTracking().Where(x=>x.HomepageSectionId==s.Id).OrderBy(x=>x.DisplayOrder).ThenBy(x=>x.Id).Select(x=>(x.ProductId??x.CategoryId??x.BrandId??x.CollectionId??x.BannerId)!.Value).Take(24).ToArrayAsync(ct);
            ProductDto[] products=[];CmsOption[] links=[];CmsBannerDto[] banners=[];
            switch(kind)
            {
                case "products":products=await Products(ids,ct);break;
                case "categories":links=(await catalog.CategoriesAsync(ct)).Where(x=>ids.Contains(x.Id)||x.AliasIds?.Any(ids.Contains)==true).Select(x=>new CmsOption(x.Id,x.Name,x.ImageUrl,x.Slug)).ToArray();break;
                case "brands":links=(await catalog.BrandsAsync(ct)).Where(x=>ids.Contains(x.Id)||x.AliasIds?.Any(ids.Contains)==true).Select(x=>new CmsOption(x.Id,x.Name,x.LogoUrl,x.Slug)).ToArray();break;
                case "collections":links=await db.Collections.AsNoTracking().Where(x=>x.IsActive&&ids.Contains(x.Id)).Select(x=>new CmsOption(x.Id,x.Name,x.ImageUrl,x.Slug)).ToArrayAsync(ct);break;
                case "hero":banners=(await VisibleBanners(now).Where(x=>ids.Contains(x.Id)).ToListAsync(ct)).Select(BannerDto).OrderBy(x=>Array.IndexOf(ids,x.Id)).ToArray();break;
                default:continue;
            }
            links=links.OrderBy(x=>{var i=Array.IndexOf(ids,x.Id);return i<0?int.MaxValue:i;}).ToArray();
            if(products.Length+links.Length+banners.Length>0)result.Add(new(kind,s.Title,s.Subtitle,products,links,banners));
        }
        return new(result.Count>0,result.ToArray());
    }
}
