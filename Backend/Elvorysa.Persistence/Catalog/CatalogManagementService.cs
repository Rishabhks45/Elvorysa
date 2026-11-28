using System.Text.Json;
using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Domain.Catalog;
using Elvorysa.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using static Elvorysa.Application.Catalog.CatalogRules;

namespace Elvorysa.Persistence.Catalog;

public sealed partial class CatalogManagementService : ICatalogManagement
{
    private readonly ElvorysaDbContext db;
    private readonly TimeProvider clock;
    public CatalogManagementService(ElvorysaDbContext db, TimeProvider clock)
    {
        this.db = db;
        this.clock = clock;
    }
    private DateTimeOffset Now => clock.GetUtcNow();
    private static T Found<T>(T? value) where T : class => value ?? throw new CatalogException("Catalog record not found.", 404);
    private async Task<T> Write<T>(Func<Task<T>> work, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        // Catalog mutations use one transaction-level lock to serialize graph
        // validation and avoid category/mapping changes racing product creation.
        await db.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(721948563)", ct);
        try
        {
            var result = await work();
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return result;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException p &&
            p.SqlState is PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.CheckViolation)
        { throw new CatalogException("Catalog data conflicts with an existing record or database constraint.", 409); }
        catch (PostgresException ex) when (ex.SqlState is PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.CheckViolation)
        { throw new CatalogException("Catalog data conflicts with an existing record or database constraint.", 409); }
    }
    private async Task Write(Func<Task> work, CancellationToken ct) =>
        _ = await Write(async () => { await work(); return true; }, ct);
    private void Audit(Guid actor, string action, string entity, Guid id, object? data = null) =>
        db.UserActivityLogs.Add(new UserActivityLog { UserId = actor, Action = action, EntityName = entity, EntityId = id, CreatedAt = Now, NewValues = data is null ? null : JsonSerializer.Serialize(data) });
    private static void Order(int value) => Require(value >= 0, "Display order cannot be negative.");
    private async Task<HashSet<Guid>> Subtree(Guid id, CancellationToken ct)
    {
        var nodes = await db.Categories.AsNoTracking().Select(x => new { x.Id, x.ParentId }).ToListAsync(ct);
        var ids = new HashSet<Guid> { id };
        var queue = new Queue<Guid>();
        queue.Enqueue(id);
        while (queue.TryDequeue(out var next))
            foreach (var node in nodes.Where(x => x.ParentId == next))
                if (ids.Add(node.Id)) queue.Enqueue(node.Id);
        return ids;
    }
    private async Task NoProductsInSubtree(Guid id, CancellationToken ct)
    {
        var ids = await Subtree(id, ct);
        Require(!await db.ProductCategories.AnyAsync(x => ids.Contains(x.CategoryId), ct), "Category hierarchy or mappings cannot be changed while products reference this subtree. Move/archive affected products first.", 409);
    }

    public async Task<IReadOnlyList<CategoryAdminDto>> ListCategoriesAsync(CancellationToken ct) =>
        await db.Categories.AsNoTracking().OrderBy(x => x.DisplayOrder).ThenBy(x => x.Name).Select(x => new CategoryAdminDto(x.Id, new CategoryInput(x.Name, x.Slug, x.ParentId, x.Description, x.ImageUrl, x.DisplayOrder, x.IsActive))).ToListAsync(ct);
    public async Task<IReadOnlyList<BrandAdminDto>> ListBrandsAsync(CancellationToken ct) =>
        await db.Brands.AsNoTracking().OrderBy(x => x.Name).Select(x => new BrandAdminDto(x.Id, new BrandInput(x.Name, x.Slug, x.Description, x.LogoUrl, x.IsFeatured, x.IsActive))).ToListAsync(ct);
    public async Task<IReadOnlyList<AttributeAdminDto>> ListAttributesAsync(CancellationToken ct) =>
        (await db.Attributes.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct)).Select(x => new AttributeAdminDto(x.Id, new AttributeInput(x.Name, x.Code, Enum.Parse<CatalogAttributeType>(x.InputType), x.Unit, x.IsActive))).ToArray();
    public async Task<IReadOnlyList<AttributeValueAdminDto>> ListAttributeValuesAsync(CancellationToken ct) =>
        await db.AttributeValues.AsNoTracking().OrderBy(x => x.DisplayOrder).ThenBy(x => x.Value).Select(x => new AttributeValueAdminDto(x.Id, new AttributeValueInput(x.AttributeId, x.Value, x.ColorCode, x.DisplayOrder, x.IsActive))).ToListAsync(ct);
    public async Task<IReadOnlyList<CategoryAttributeAdminDto>> ListCategoryAttributesAsync(CancellationToken ct) =>
        await db.CategoryAttributes.AsNoTracking().OrderBy(x => x.DisplayOrder).Select(x => new CategoryAttributeAdminDto(x.Id, new CategoryAttributeInput(x.CategoryId, x.AttributeId, x.IsRequired, x.IsFilterable, x.IsVariantAxis, x.DisplayOrder))).ToListAsync(ct);

    public Task<Guid> SaveCategoryAsync(Guid? id, CategoryInput input, Guid actor, CancellationToken ct) => Write(async () =>
    {
        var x = id.HasValue ? Found(await db.Categories.FindAsync(new object[] { id.Value }, ct)) : new Category { CreatedAt = Now, CreatedBy = actor };
        Require(!x.IsDeleted, "Category not found.", 404);
        var name = Required(input.Name, 160, "Name"); var slug = Slug(input.Slug, 180); Order(input.DisplayOrder);
        if (input.ParentId is Guid parent)
        {
            var p = Found(await db.Categories.SingleOrDefaultAsync(v => v.Id == parent, ct));
            Require(p.IsActive, "Parent category must be active.");
            Require(!(await Subtree(x.Id, ct)).Contains(parent), "Category hierarchy cannot contain a cycle.");
        }
        if (id.HasValue && x.ParentId != input.ParentId) await NoProductsInSubtree(x.Id, ct);
        if (!input.IsActive)
        {
            await NoProductsInSubtree(x.Id, ct);
            Require(!await db.Categories.AnyAsync(v => v.ParentId == x.Id && v.IsActive, ct), "Deactivate active children first.", 409);
        }
        x.Name = name; x.Slug = slug; x.ParentId = input.ParentId; x.Description = Optional(input.Description, 50000, "Description");
        x.ImageUrl = ImageUrl(input.ImageUrl); x.DisplayOrder = input.DisplayOrder; x.IsActive = input.IsActive; x.UpdatedAt = Now; x.UpdatedBy = actor;
        if (!id.HasValue) db.Categories.Add(x);
        Audit(actor, id.HasValue ? "CategoryUpdated" : "CategoryCreated", "Category", x.Id);
        return x.Id;
    }, ct);
    public Task ArchiveCategoryAsync(Guid id, Guid actor, CancellationToken ct) => Write(async () =>
    {
        var x = Found(await db.Categories.SingleOrDefaultAsync(v => v.Id == id, ct));
        await NoProductsInSubtree(id, ct);
        Require(!await db.Categories.AnyAsync(v => v.ParentId == id, ct) &&
            !await db.CategoryAttributes.AnyAsync(v => v.CategoryId == id, ct) &&
            !await db.CouponCategories.AnyAsync(v => v.CategoryId == id, ct) &&
            !await db.HomepageSectionItems.AnyAsync(v => v.CategoryId == id, ct), "Category is referenced by other catalog records.", 409);
        x.IsDeleted = true; x.IsActive = false; x.UpdatedAt = Now; x.UpdatedBy = actor;
        Audit(actor, "CategoryArchived", "Category", id);
    }, ct);

    public Task<Guid> SaveBrandAsync(Guid? id, BrandInput input, Guid actor, CancellationToken ct) => Write(async () =>
    {
        var x = id.HasValue ? Found(await db.Brands.SingleOrDefaultAsync(v => v.Id == id, ct)) : new Brand { CreatedAt = Now, CreatedBy = actor };
        if (!input.IsActive) Require(!await db.Products.AnyAsync(v => v.BrandId == x.Id && v.Status == ProductStatus.Active, ct), "Deactivate active products first.", 409);
        x.Name = Required(input.Name, 160, "Name"); x.Slug = Slug(input.Slug, 180); x.Description = Optional(input.Description, 50000, "Description");
        x.LogoUrl = ImageUrl(input.LogoUrl); x.IsFeatured = input.IsFeatured; x.IsActive = input.IsActive; x.UpdatedAt = Now; x.UpdatedBy = actor;
        if (!id.HasValue) db.Brands.Add(x);
        Audit(actor, id.HasValue ? "BrandUpdated" : "BrandCreated", "Brand", x.Id);
        return x.Id;
    }, ct);
    public Task ArchiveBrandAsync(Guid id, Guid actor, CancellationToken ct) => Write(async () =>
    {
        var x = Found(await db.Brands.SingleOrDefaultAsync(v => v.Id == id, ct));
        Require(!await db.Products.AnyAsync(v => v.BrandId == id, ct) && !await db.HomepageSectionItems.AnyAsync(v => v.BrandId == id, ct), "Brand is referenced by products or homepage.", 409);
        x.IsDeleted = true; x.IsActive = false; x.UpdatedAt = Now; x.UpdatedBy = actor;
        Audit(actor, "BrandArchived", "Brand", id);
    }, ct);

    private async Task<bool> AttributeUsed(Guid id, CancellationToken ct) =>
        await db.CategoryAttributes.AnyAsync(v => v.AttributeId == id, ct) ||
        await db.ProductAttributes.AnyAsync(v => v.AttributeId == id, ct) ||
        await db.ProductVariantAttributes.AnyAsync(v => v.AttributeId == id, ct);
    private async Task<bool> ValueUsed(Guid id, CancellationToken ct) =>
        await db.ProductAttributes.AnyAsync(v => v.AttributeValueId == id, ct) ||
        await db.ProductVariantAttributes.AnyAsync(v => v.AttributeValueId == id, ct);

    public Task<Guid> SaveAttributeAsync(Guid? id, AttributeInput input, Guid actor, CancellationToken ct) => Write(async () =>
    {
        Require(Enum.IsDefined(input.InputType), "Invalid attribute type.");
        var x = id.HasValue ? Found(await db.Attributes.SingleOrDefaultAsync(v => v.Id == id, ct)) : new AttributeDefinition { CreatedAt = Now, CreatedBy = actor };
        var code = Code(input.Code);
        var unit = Optional(input.Unit, 40, "Unit");
        if (id.HasValue && (x.InputType != input.InputType.ToString() || x.Code != code || x.Unit != unit || !input.IsActive))
            Require(!await AttributeUsed(x.Id, ct) && !await db.AttributeValues.AnyAsync(v => v.AttributeId == x.Id, ct), "Referenced attributes cannot change type, code, unit or become inactive.", 409);
        x.Name = Required(input.Name, 160, "Name"); x.Code = code; x.InputType = input.InputType.ToString(); x.Unit = unit;
        x.IsActive = input.IsActive; x.UpdatedAt = Now; x.UpdatedBy = actor;
        if (!id.HasValue) db.Attributes.Add(x);
        Audit(actor, id.HasValue ? "AttributeUpdated" : "AttributeCreated", "Attribute", x.Id);
        return x.Id;
    }, ct);
    public Task ArchiveAttributeAsync(Guid id, Guid actor, CancellationToken ct) => Write(async () =>
    {
        var x = Found(await db.Attributes.SingleOrDefaultAsync(v => v.Id == id, ct));
        Require(!await AttributeUsed(id, ct) && !await db.AttributeValues.AnyAsync(v => v.AttributeId == id, ct), "Attribute has dependent mappings, values or products.", 409);
        x.IsDeleted = true; x.IsActive = false; x.UpdatedAt = Now; x.UpdatedBy = actor;
        Audit(actor, "AttributeArchived", "Attribute", id);
    }, ct);
    public Task<Guid> SaveAttributeValueAsync(Guid? id, AttributeValueInput input, Guid actor, CancellationToken ct) => Write(async () =>
    {
        var a = Found(await db.Attributes.SingleOrDefaultAsync(v => v.Id == input.AttributeId && v.IsActive, ct));
        var type = Enum.Parse<CatalogAttributeType>(a.InputType);
        Require(ChoiceType(type), "Attribute type does not accept predefined values.");
        var x = id.HasValue ? Found(await db.AttributeValues.SingleOrDefaultAsync(v => v.Id == id, ct)) : new AttributeValue { CreatedAt = Now };
        Require(!id.HasValue || x.AttributeId == input.AttributeId, "Attribute ownership cannot be changed.", 409);
        if (!input.IsActive) Require(!await ValueUsed(x.Id, ct), "Attribute value is used by products.", 409);
        var color = Optional(input.ColorCode, 16, "Color");
        if (type == CatalogAttributeType.Color) Require(color is not null && System.Text.RegularExpressions.Regex.IsMatch(color, "^#[0-9a-fA-F]{6}$"), "Provide a six-digit hex color.");
        else Require(color is null, "Color code is only supported by Color attributes.");
        Order(input.DisplayOrder);
        x.AttributeId = input.AttributeId; x.Value = Required(input.Value, 200, "Value"); x.ColorCode = color; x.DisplayOrder = input.DisplayOrder; x.IsActive = input.IsActive; x.UpdatedAt = Now;
        if (!id.HasValue) db.AttributeValues.Add(x);
        Audit(actor, id.HasValue ? "AttributeValueUpdated" : "AttributeValueCreated", "AttributeValue", x.Id);
        return x.Id;
    }, ct);
    public Task ArchiveAttributeValueAsync(Guid id, Guid actor, CancellationToken ct) => Write(async () =>
    {
        var x = Found(await db.AttributeValues.SingleOrDefaultAsync(v => v.Id == id, ct));
        Require(!await ValueUsed(id, ct), "Attribute value is used by products.", 409);
        x.IsDeleted = true; x.IsActive = false; x.UpdatedAt = Now;
        Audit(actor, "AttributeValueArchived", "AttributeValue", id);
    }, ct);
    public Task<Guid> SaveCategoryAttributeAsync(Guid? id, CategoryAttributeInput input, Guid actor, CancellationToken ct) => Write(async () =>
    {
        _ = Found(await db.Categories.SingleOrDefaultAsync(v => v.Id == input.CategoryId && v.IsActive, ct));
        var attribute = Found(await db.Attributes.SingleOrDefaultAsync(v => v.Id == input.AttributeId && v.IsActive, ct));
        Require(!input.IsVariantAxis || AxisType(Enum.Parse<CatalogAttributeType>(attribute.InputType)), "Variant axes must be Dropdown or Color.");
        Order(input.DisplayOrder);
        var existing = await db.CategoryAttributes.IgnoreQueryFilters().SingleOrDefaultAsync(v => v.CategoryId == input.CategoryId && v.AttributeId == input.AttributeId, ct);
        var x = id.HasValue ? Found(await db.CategoryAttributes.SingleOrDefaultAsync(v => v.Id == id, ct)) : existing is { IsDeleted: true } ? existing : new CategoryAttribute { CreatedAt = Now };
        Require(!id.HasValue || (x.CategoryId == input.CategoryId && x.AttributeId == input.AttributeId), "Mapping ownership cannot be changed.", 409);
        if (!id.HasValue || x.IsRequired != input.IsRequired || x.IsVariantAxis != input.IsVariantAxis) await NoProductsInSubtree(input.CategoryId, ct);
        x.CategoryId = input.CategoryId; x.AttributeId = input.AttributeId; x.IsRequired = input.IsRequired; x.IsFilterable = input.IsFilterable; x.IsVariantAxis = input.IsVariantAxis; x.DisplayOrder = input.DisplayOrder; x.IsDeleted = false; x.UpdatedAt = Now;
        if (!id.HasValue && existing is not { IsDeleted: true }) db.CategoryAttributes.Add(x);
        Audit(actor, id.HasValue ? "CategoryAttributeUpdated" : "CategoryAttributeCreated", "CategoryAttribute", x.Id);
        return x.Id;
    }, ct);
    public Task ArchiveCategoryAttributeAsync(Guid id, Guid actor, CancellationToken ct) => Write(async () =>
    {
        var x = Found(await db.CategoryAttributes.SingleOrDefaultAsync(v => v.Id == id, ct));
        await NoProductsInSubtree(x.CategoryId, ct);
        x.IsDeleted = true; x.UpdatedAt = Now;
        Audit(actor, "CategoryAttributeArchived", "CategoryAttribute", id);
    }, ct);

    public async Task<IReadOnlyList<EffectiveAttributeDto>> EffectiveAttributesAsync(Guid categoryId, CancellationToken ct)
    {
        var categories = await db.Categories.AsNoTracking().Where(x => x.IsActive).ToDictionaryAsync(x => x.Id, ct);
        var chain = new List<Guid>(); Guid? current = categoryId;
        while (current.HasValue)
        {
            Require(categories.TryGetValue(current.Value, out var category), "Category or parent is missing/inactive.", 404);
            Require(!chain.Contains(current.Value), "Category hierarchy has a cycle.", 409);
            chain.Add(current.Value); current = category!.ParentId;
        }
        var mappings = await db.CategoryAttributes.AsNoTracking().Where(x => chain.Contains(x.CategoryId)).ToListAsync(ct);
        var effective = mappings.OrderBy(x => chain.IndexOf(x.CategoryId)).GroupBy(x => x.AttributeId).Select(x => x.First()).ToArray();
        var ids = effective.Select(x => x.AttributeId).ToArray();
        var attrs = await db.Attributes.AsNoTracking().Where(x => x.IsActive && ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, ct);
        var values = await db.AttributeValues.AsNoTracking().Where(x => x.IsActive && ids.Contains(x.AttributeId)).OrderBy(x => x.DisplayOrder).ThenBy(x => x.Value).ToListAsync(ct);
        return effective.Where(x => attrs.ContainsKey(x.AttributeId)).OrderBy(x => x.DisplayOrder).Select(x =>
        {
            var a = attrs[x.AttributeId];
            return new EffectiveAttributeDto(a.Id, a.Name, a.Code, Enum.Parse<CatalogAttributeType>(a.InputType), a.Unit, x.IsRequired, x.IsFilterable, x.IsVariantAxis, x.DisplayOrder,
                values.Where(v => v.AttributeId == a.Id).Select(v => new AttributeValueAdminDto(v.Id, new AttributeValueInput(v.AttributeId, v.Value, v.ColorCode, v.DisplayOrder, v.IsActive))).ToArray());
        }).ToArray();
    }
}
