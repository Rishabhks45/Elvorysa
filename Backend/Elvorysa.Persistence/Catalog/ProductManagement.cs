using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Domain.Catalog;
using Elvorysa.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using static Elvorysa.Application.Catalog.CatalogRules;
using InventoryRow = Elvorysa.Domain.Catalog.Inventory;

namespace Elvorysa.Persistence.Catalog;

public sealed partial class CatalogManagementService
{
    public async Task<PageResult<ProductAdminSummary>> ListProductsAsync(CatalogAdminSearch search, CancellationToken ct)
    {
        var q = db.Products.AsNoTracking();
        if (search.BrandId is Guid brand) q = q.Where(p => p.BrandId == brand);
        if (search.CategoryId is Guid category)
        {
            var all=await db.Categories.AsNoTracking().Select(x=>new{x.Id,x.ParentId}).ToListAsync(ct);
            var ids=new HashSet<Guid>{category};var queue=new Queue<Guid>();queue.Enqueue(category);
            while(queue.TryDequeue(out var current))foreach(var child in all.Where(x=>x.ParentId==current))if(ids.Add(child.Id))queue.Enqueue(child.Id);
            q=q.Where(p=>p.Categories.Any(c=>ids.Contains(c.CategoryId)));
        }
        if (search.Status is CatalogProductStatus status) q = q.Where(p => p.Status == (ProductStatus)(int)status);
        if (!string.IsNullOrWhiteSpace(search.Query))
        {
            var term = "%" + search.Query.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            q = q.Where(p => EF.Functions.ILike(p.Name, term, "\\") || EF.Functions.ILike(p.Brand.Name,term,"\\") || p.Variants.Any(v => EF.Functions.ILike(v.Sku, term, "\\")));
        }
        var total = await q.CountAsync(ct);
        var rows = await q.OrderBy(p => p.Name).ThenBy(p => p.Id).Skip((search.Page - 1) * search.PageSize).Take(search.PageSize)
            .Select(p => new ProductAdminSummary(p.Id, p.Name, p.Slug, p.BrandId, (CatalogProductStatus)(int)p.Status, p.Variants.Count,p.Categories.Where(c=>c.IsPrimary).Select(c=>(Guid?)c.CategoryId).FirstOrDefault(),db.ProductImages.Where(i=>i.ProductId==p.Id&&i.ProductVariantId==null).OrderByDescending(i=>i.IsPrimary).ThenBy(i=>i.DisplayOrder).Select(i=>i.ImageUrl).FirstOrDefault(),p.Variants.Min(v=>(decimal?)v.SellingPrice),p.Variants.Max(v=>(decimal?)v.SellingPrice),p.Variants.Sum(v=>v.Inventory==null?0:v.Inventory.Quantity))).ToListAsync(ct);
        return new(rows, total, search.Page, search.PageSize);
    }

    private async Task<ProductAdminDto> ReadProduct(Guid id, bool includeCost, CancellationToken ct)
    {
        var p = Found(await db.Products.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct));
        var categories = await db.ProductCategories.AsNoTracking().Where(x => x.ProductId == id).ToListAsync(ct);
        var specs = await db.ProductAttributes.AsNoTracking().Where(x => x.ProductId == id).ToListAsync(ct);
        var variants = await db.ProductVariants.AsNoTracking().Where(x => x.ProductId == id).Include(x => x.Inventory).OrderBy(x => x.Sku).ToListAsync(ct);
        var variantIds = variants.Select(x => x.Id).ToArray();
        var options = await db.ProductVariantAttributes.AsNoTracking().Where(x => variantIds.Contains(x.ProductVariantId)).ToListAsync(ct);
        var images = await db.ProductImages.AsNoTracking().Where(x => x.ProductId == id).OrderBy(x => x.DisplayOrder).ToListAsync(ct);
        var skuById = variants.ToDictionary(x => x.Id, x => x.Sku);
        return new ProductAdminDto(p.Id, p.Name, p.Slug, p.BrandId, p.Description, categories.FirstOrDefault(x => x.IsPrimary)?.CategoryId ?? Guid.Empty,
            categories.Select(x => x.CategoryId).ToArray(), specs.Select(x => new SpecificationInput(x.AttributeId, x.AttributeValueId, x.TextValue, x.NumberValue, x.BooleanValue)).ToArray(),
            variants.Select(v => new VariantAdminDto(v.Id, v.Sku, v.Mrp, v.SellingPrice, includeCost ? v.CostPrice : null, options.Where(o => o.ProductVariantId == v.Id).Select(o => new VariantOptionInput(o.AttributeId, o.AttributeValueId)).ToArray(), v.Barcode, v.IsActive,
                v.Inventory?.Quantity ?? 0, v.Inventory?.ReservedQuantity ?? 0, v.Inventory?.AvailableQuantity ?? 0, v.Inventory?.LowStockThreshold ?? 0, v.WeightGrams, v.LengthCm, v.WidthCm, v.HeightCm)).ToArray(),
            images.Select(x => new ProductImageInput(x.ImageUrl, x.ProductVariantId.HasValue ? skuById.GetValueOrDefault(x.ProductVariantId.Value) : null, x.AltText, x.IsPrimary, x.DisplayOrder)).ToArray(),
            (CatalogProductStatus)(int)p.Status, p.Ingredients, p.Benefits, p.HowToUse, p.Warnings, p.HsnCode, p.TaxRateId, p.MetaTitle, p.MetaDescription,p.ReturnWindowDays);
    }
    public Task<ProductAdminDto> GetProductAsync(Guid id, bool includeCost, CancellationToken ct) => ReadProduct(id, includeCost, ct);

    public async Task<PublicProductDetail> GetPublicProductAsync(string slug, CancellationToken ct)
    {
        var normalized = Slug(slug, 220);
        var p = Found(await db.Products.AsNoTracking().Where(x => x.Slug == normalized && x.Status == ProductStatus.Active && x.Brand.IsActive && x.Variants.Any(v => v.IsActive))
            .Select(x => new { x.Id, Brand = x.Brand.Name }).SingleOrDefaultAsync(ct));
        var product = await ReadProduct(p.Id, false, ct);
        var axes = await EffectiveAttributesAsync(product.PrimaryCategoryId, ct);
        var byId = axes.ToDictionary(x => x.AttributeId);
        var activeSkus = product.Variants.Where(x => x.IsActive).Select(x => x.Sku).ToHashSet(StringComparer.Ordinal);
        return new PublicProductDetail(product.Id, product.Name, product.Slug, p.Brand, product.Description, product.Ingredients, product.Benefits, product.HowToUse, product.Warnings,
            product.Variants.Where(x => x.IsActive).Select(x => new PublicVariantDetail(x.Id, x.Sku, x.Mrp, x.SellingPrice, x.AvailableQuantity, x.Options)).ToArray(),
            product.Images.Where(x => x.VariantSku is null || activeSkus.Contains(x.VariantSku)).ToArray(),
            product.Specifications.Where(x => byId.ContainsKey(x.AttributeId)).Select(x =>
            {
                var attr = byId[x.AttributeId];
                var val = x.AttributeValueId.HasValue ? attr.Values.FirstOrDefault(v => v.Id == x.AttributeValueId.Value)?.Data.Value : x.TextValue;
                return new PublicSpecificationDto(attr.Name, attr.Code, val, x.NumberValue, x.BooleanValue, attr.Unit);
            }).ToArray(), axes.Where(x => x.IsVariantAxis).Select(x => x with { Values = x.Values.Where(v => product.Variants.Any(s => s.IsActive && s.Options.Any(o => o.AttributeValueId == v.Id))).ToArray() }).ToArray(), product.MetaTitle, product.MetaDescription);
    }

    public async Task<IReadOnlyList<VariantCombinationDto>> GenerateVariantsAsync(Guid categoryId, GenerateVariantsRequest input, CancellationToken ct)
    {
        var combinations = Generate(input.Axes);
        var mappings = (await EffectiveAttributesAsync(categoryId, ct)).Where(x => x.IsVariantAxis).ToDictionary(x => x.AttributeId);
        Require(mappings.Values.Where(x => x.IsRequired).All(x => input.Axes.Any(a => a.AttributeId == x.AttributeId)), "Required variant axis missing.");
        foreach (var a in input.Axes)
            Require(mappings.TryGetValue(a.AttributeId, out var m) && a.ValueIds.All(v => m.Values.Any(x => x.Id == v)), "Axis or value is not mapped to the primary category.");
        return combinations;
    }

    private static void ValidateSpecifications(IReadOnlyList<SpecificationInput> specs, IReadOnlyDictionary<Guid, EffectiveAttributeDto> mappings)
    {
        foreach (var group in specs.GroupBy(x => x.AttributeId))
        {
            Require(mappings.TryGetValue(group.Key, out var a) && !a.IsVariantAxis, "Specification must be a mapped non-variant attribute.");
            Require(a!.InputType == CatalogAttributeType.MultiSelect || group.Count() == 1, "Only multi-select specifications accept multiple values.");
            Require(group.Select(x => x.AttributeValueId).Distinct().Count() == group.Count(), "Duplicate specification value.");
            foreach (var s in group)
            {
                var populated = (s.AttributeValueId.HasValue ? 1 : 0) + (s.TextValue is not null ? 1 : 0) + (s.NumberValue.HasValue ? 1 : 0) + (s.BooleanValue.HasValue ? 1 : 0);
                Require(populated == 1, "Each specification must contain exactly one value.");
                if (ChoiceType(a.InputType)) Require(s.AttributeValueId.HasValue && a.Values.Any(x => x.Id == s.AttributeValueId.Value), "Invalid specification option.");
                else if (a.InputType is CatalogAttributeType.Text or CatalogAttributeType.Textarea) _ = Required(s.TextValue, 10000, "Specification text");
                else if (a.InputType is CatalogAttributeType.Number or CatalogAttributeType.Measurement)
                    Require(s.NumberValue.HasValue && Math.Abs(s.NumberValue.Value) <= 99999999999999.9999m && decimal.Round(s.NumberValue.Value, 4) == s.NumberValue.Value && (a.InputType != CatalogAttributeType.Measurement || s.NumberValue >= 0), "Invalid numeric specification.");
                else Require(a.InputType == CatalogAttributeType.Boolean && s.BooleanValue.HasValue, "Invalid boolean specification.");
            }
        }
        Require(mappings.Values.Where(a => a.IsRequired && !a.IsVariantAxis).All(a => specs.Any(s => s.AttributeId == a.AttributeId)), "Required specification missing.");
    }

    public Task<Guid> SaveProductAsync(Guid? id, ProductInput input, Guid actor, bool canChangeCost, CancellationToken ct) =>
        Write(() => SaveProductCore(id, input, actor, canChangeCost, ct), ct);

    private async Task<Guid> SaveProductCore(Guid? id, ProductInput input, Guid actor, bool canChangeCost, CancellationToken ct)
    {
        var validation = await new ProductInputValidator().ValidateAsync(input, ct);
        Require(validation.IsValid, string.Join(" ", validation.Errors.Select(e => e.ErrorMessage)));
        Require(input.Specifications.All(x => x is not null) && input.Variants.All(x => x is not null) && input.Images.All(x => x is not null), "Catalog lists cannot contain null items.");
        var categories = input.CategoryIds.Distinct().ToArray();
        Require(categories.Length == input.CategoryIds.Count && categories.Contains(input.PrimaryCategoryId), "Select distinct categories including the primary category.");
        Require(await db.Categories.CountAsync(x => categories.Contains(x.Id) && x.IsActive, ct) == categories.Length, "All assigned categories must be active.");
        Require(await db.Brands.AnyAsync(x => x.Id == input.BrandId && x.IsActive, ct), "Brand must be active.");
        if (input.TaxRateId.HasValue) Require(await db.TaxRates.AnyAsync(x => x.Id == input.TaxRateId && x.IsActive, ct), "Invalid tax rate.");
        var mappings = (await EffectiveAttributesAsync(input.PrimaryCategoryId, ct)).ToDictionary(x => x.AttributeId);
        ValidateSpecifications(input.Specifications, mappings);
        var requiredAxes = mappings.Values.Where(x => x.IsVariantAxis && x.IsRequired).Select(x => x.AttributeId).ToHashSet();
        var skuSet = new HashSet<string>(StringComparer.Ordinal);
        var comboSet = new HashSet<string>(StringComparer.Ordinal);
        var barcodeSet = new HashSet<string>(StringComparer.Ordinal);
        HashSet<Guid>? commonAxes = null;
        foreach (var v in input.Variants)
        {
            if(v.Options is null||v.Options.Any(x=>x is null))throw new CatalogException("Variant options are required.");
            var key = CombinationKey(v.Options);
            Require(skuSet.Add(Sku(v.Sku)) && comboSet.Add(key), "Duplicate SKU or variant combination.");
            var barcode = Optional(v.Barcode, 100, "Barcode");
            Require(barcode is null || barcodeSet.Add(barcode), "Duplicate barcode.");
            Require(Money(v.Mrp) && v.Mrp > 0 && Money(v.SellingPrice) && v.SellingPrice <= v.Mrp && Money(v.CostPrice), "Invalid variant prices.");
            Require(Measure(v.WeightGrams) && Measure(v.LengthCm) && Measure(v.WidthCm) && Measure(v.HeightCm), "Invalid dimensions.");
            Require(v.OpeningQuantity >= 0 && v.LowStockThreshold >= 0, "Stock values cannot be negative.");
            var axes = v.Options.Select(x => x.AttributeId).ToHashSet();
            Require(requiredAxes.IsSubsetOf(axes), "Required variant axis missing.");
            commonAxes ??= axes;
            Require(commonAxes.SetEquals(axes), "All variants must use the same attribute axes.");
            foreach (var o in v.Options)
                Require(mappings.TryGetValue(o.AttributeId, out var m) && m.IsVariantAxis && m.Values.Any(x => x.Id == o.AttributeValueId), "Variant option is not mapped or active.");
        }
        Require(input.Status != CatalogProductStatus.Active || input.Variants.Any(v => v.IsActive), "An active product must have an active SKU.");
        var imageScopes = new HashSet<string>();
        foreach (var image in input.Images)
        {
            Require(ImageUrl(image.ImageUrl) is not null, "Image URL is required.");
            _ = Optional(image.AltText, 250, "Alt text"); Order(image.DisplayOrder);
            var scope = image.VariantSku is null ? "" : Sku(image.VariantSku);
            Require(scope == "" || skuSet.Contains(scope), "Image SKU does not belong to the product.");
            if (image.IsPrimary) Require(imageScopes.Add(scope), "Only one primary image per product or variant.");
        }

        var p = id.HasValue ? Found(await db.Products.SingleOrDefaultAsync(x => x.Id == id, ct)) : new Product { CreatedAt = Now, CreatedBy = actor };
        if (input.Status == CatalogProductStatus.Active)
            Require(!await db.ProductBundles.AnyAsync(x => x.ProductId == p.Id, ct), "Bundle parent products cannot be activated as ordinary SKUs. Publish the component bundle through Marketing instead.", 409);
        var existing = id.HasValue ? await db.ProductVariants.Where(x => x.ProductId == p.Id).Include(x => x.Inventory).ToDictionaryAsync(x => x.Id, ct) : new Dictionary<Guid, ProductVariant>();
        var supplied = input.Variants.Where(v => v.Id.HasValue).Select(v => v.Id!.Value).ToArray();
        Require(supplied.Distinct().Count() == supplied.Length && existing.Keys.ToHashSet().SetEquals(supplied), "Every existing SKU must be retained by ID; deactivate it rather than removing it.", 409);
        var slug = Slug(input.Slug, 220);
        Require(!await db.Products.IgnoreQueryFilters().AnyAsync(x => x.Slug == slug && x.Id != p.Id, ct), "Product slug already exists.", 409);
        p.Name = Required(input.Name, 200, "Name"); p.Slug = slug; p.BrandId = input.BrandId;
        p.Description = input.Description.Trim(); p.Status = (ProductStatus)(int)input.Status;
        p.Ingredients = Optional(input.Ingredients, 50000, "Ingredients"); p.Benefits = Optional(input.Benefits, 50000, "Benefits");
        p.HowToUse = Optional(input.HowToUse, 50000, "How to use"); p.Warnings = Optional(input.Warnings, 50000, "Warnings");
        p.HsnCode = Optional(input.HsnCode, 20, "HSN"); p.TaxRateId = input.TaxRateId;
        Require(input.ReturnWindowDays is null or (>=0 and <=365), "Product return window must be between 0 and 365 days or inherit the store policy.");
        if(canChangeCost)p.ReturnWindowDays=input.ReturnWindowDays;
        p.MetaTitle = Optional(input.MetaTitle, 200, "Meta title"); p.MetaDescription = Optional(input.MetaDescription, 500, "Meta description");
        p.UpdatedBy = actor; p.UpdatedAt = Now;
        if (!id.HasValue) db.Products.Add(p);

        // These owned association rows have no incoming foreign keys. Replacing
        // them atomically avoids filtered-unique-index ordering conflicts.
        if (id.HasValue)
        {
            await db.ProductCategories.IgnoreQueryFilters().Where(x => x.ProductId == p.Id).ExecuteDeleteAsync(ct);
            await db.ProductAttributes.IgnoreQueryFilters().Where(x => x.ProductId == p.Id).ExecuteDeleteAsync(ct);
            await db.ProductImages.IgnoreQueryFilters().Where(x => x.ProductId == p.Id).ExecuteDeleteAsync(ct);
        }
        db.ProductCategories.AddRange(categories.Select(c => new ProductCategory { ProductId = p.Id, CategoryId = c, IsPrimary = c == input.PrimaryCategoryId, CreatedAt = Now }));
        db.ProductAttributes.AddRange(input.Specifications.Select(s => new ProductAttribute { ProductId = p.Id, AttributeId = s.AttributeId, AttributeValueId = s.AttributeValueId, TextValue = s.TextValue?.Trim(), NumberValue = s.NumberValue, BooleanValue = s.BooleanValue, CreatedAt = Now }));

        var variantBySku = new Dictionary<string, Guid>(StringComparer.Ordinal);
        foreach (var v in input.Variants)
        {
            var sku = Sku(v.Sku); var key = CombinationKey(v.Options);
            var row = v.Id.HasValue ? existing[v.Id.Value] : new ProductVariant { ProductId = p.Id, Sku = sku, CombinationKey = key, CreatedAt = Now, CreatedBy = actor };
            if (v.Id.HasValue)
            {
                Require(row.Sku == sku && row.CombinationKey == key, "Existing SKU and variant combination are immutable.", 409);
                Require(canChangeCost || v.CostPrice == 0 || v.CostPrice == row.CostPrice, "Only Admin can modify cost prices.", 403);
                Require(v.OpeningQuantity == 0, "Use inventory adjustments for existing SKUs.");
                Require(row.Inventory is not null, "Existing SKU has no inventory record.", 409);
                if (!v.IsActive) Require(row.Inventory!.ReservedQuantity == 0, "SKU with reserved inventory cannot be deactivated.", 409);
                row.Inventory!.LowStockThreshold = v.LowStockThreshold; row.Inventory.UpdatedAt = Now;
            }
            else
            {
                Require(!await db.ProductVariants.IgnoreQueryFilters().AnyAsync(x => x.Sku == sku, ct), $"SKU {sku} already exists.", 409);
                Require(canChangeCost || v.CostPrice == 0, "Only Admin can set cost prices.", 403);
                db.ProductVariants.Add(row);
                db.ProductVariantAttributes.AddRange(v.Options.Select(o => new ProductVariantAttribute { ProductVariantId = row.Id, AttributeId = o.AttributeId, AttributeValueId = o.AttributeValueId, CreatedAt = Now }));
                db.Inventory.Add(new InventoryRow { ProductVariantId = row.Id, Quantity = v.OpeningQuantity, ReservedQuantity = 0, LowStockThreshold = v.LowStockThreshold, CreatedAt = Now });
                if (v.OpeningQuantity > 0) db.InventoryTransactions.Add(new InventoryTransaction { ProductVariantId = row.Id, Type = "Opening", QuantityChange = v.OpeningQuantity, PreviousQuantity = 0, NewQuantity = v.OpeningQuantity, ReferenceType = "Product", ReferenceId = p.Id, CreatedBy = actor, CreatedAt = Now });
            }
            row.Barcode = Optional(v.Barcode, 100, "Barcode");
            row.Mrp = v.Mrp; row.SellingPrice = v.SellingPrice;
            if (canChangeCost) row.CostPrice = v.CostPrice;
            row.WeightGrams = v.WeightGrams; row.LengthCm = v.LengthCm; row.WidthCm = v.WidthCm; row.HeightCm = v.HeightCm;
            row.IsActive = v.IsActive; row.UpdatedAt = Now; row.UpdatedBy = actor;
            variantBySku.Add(sku, row.Id);
        }
        db.ProductImages.AddRange(input.Images.Select(image => new ProductImage { ProductId = p.Id, ProductVariantId = image.VariantSku is null ? null : variantBySku[Sku(image.VariantSku)], ImageUrl = ImageUrl(image.ImageUrl)!, AltText = Optional(image.AltText, 250, "Alt text"), IsPrimary = image.IsPrimary, DisplayOrder = image.DisplayOrder, CreatedAt = Now }));
        Audit(actor, id.HasValue ? "ProductUpdated" : "ProductCreated", "Product", p.Id);
        return p.Id;
    }

    public Task ArchiveProductAsync(Guid id, Guid actor, CancellationToken ct) => Write(async () =>
    {
        var p = Found(await db.Products.SingleOrDefaultAsync(x => x.Id == id, ct));
        Require(!await db.Inventory.AnyAsync(x => x.ProductVariant.ProductId == id && (x.Quantity != 0 || x.ReservedQuantity != 0), ct), "Clear stock and reservations before archiving a product.", 409);
        Require(!await db.OrderItems.AnyAsync(x => db.ProductVariants.IgnoreQueryFilters().Any(v => v.Id == x.ProductVariantId && v.ProductId == id), ct), "Products with order history must be deactivated rather than archived to preserve return workflows.", 409);
        p.IsDeleted = true; p.Status = ProductStatus.Inactive; p.UpdatedAt = Now; p.UpdatedBy = actor;
        await db.ProductVariants.Where(x => x.ProductId == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsActive, false).SetProperty(x => x.UpdatedAt, (DateTimeOffset?)Now), ct);
        await db.ProductCategories.Where(x => x.ProductId == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDeleted, true).SetProperty(x => x.UpdatedAt, (DateTimeOffset?)Now), ct);
        Audit(actor, "ProductArchived", "Product", id);
    }, ct);

    public Task<ProductImportResult> ImportProductsAsync(ProductImportRequest input, Guid actor, bool canChangeCost, CancellationToken ct) => Write(async () =>
    {
        Require(input.Products is { Count: > 0 and <= 500 } && input.Products.All(x => x is not null && x.Variants is not null) && input.Products.Sum(x => (long)x.Variants.Count) <= 500, "Import supports up to 500 products and 500 total SKUs.");
        var ids = new List<Guid>();
        foreach (var product in input.Products)
        {
            Require(product.Status == CatalogProductStatus.Draft && product.Variants.All(v => v is not null && v.Id is null), "Imports create new draft products only.");
            ids.Add(await SaveProductCore(null, product, actor, canChangeCost, ct));
            await db.SaveChangesAsync(ct);
        }
        return new ProductImportResult(ids);
    }, ct);

    public Task<BulkPriceResult> UpdatePricesAsync(BulkPriceRequest input, Guid actor, CancellationToken ct) => Write(async () =>
    {
        Require(input.VariantIds is { Count: > 0 and <= 500 } && input.VariantIds.Distinct().Count() == input.VariantIds.Count && input.Percentage >= -100 && input.Percentage <= 1000 && decimal.Round(input.Percentage, 4) == input.Percentage, "Select 1-500 distinct variants and a percentage between -100 and 1000.");
        var rows = await db.ProductVariants.Where(x => input.VariantIds.Contains(x.Id) && !x.Product.IsDeleted).ToListAsync(ct);
        Require(rows.Count == input.VariantIds.Count, "Some variants do not exist or are archived.", 404);
        foreach (var v in rows)
        {
            var price = decimal.Round(v.SellingPrice * (1 + input.Percentage / 100m), 2, MidpointRounding.AwayFromZero);
            Require(Money(price) && price <= v.Mrp, $"Updated selling price for SKU {v.Sku} exceeds MRP or allowed precision.");
            var old = v.SellingPrice;
            v.SellingPrice = price; v.UpdatedAt = Now; v.UpdatedBy = actor;
            Audit(actor, "VariantPriceUpdated", "ProductVariant", v.Id, new { PreviousSellingPrice = old, SellingPrice = price });
        }
        return new BulkPriceResult(rows.Count);
    }, ct);
}
