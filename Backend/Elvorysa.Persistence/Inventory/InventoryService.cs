using System.Text.Json;
using Elvorysa.Application.Inventory;
using Elvorysa.Contracts;
using Elvorysa.Domain.Catalog;
using Elvorysa.Domain.Identity;
using Elvorysa.Domain.Inventory;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using static Elvorysa.Application.Inventory.StockRules;
using InventoryRow = Elvorysa.Domain.Catalog.Inventory;

namespace Elvorysa.Persistence.Inventory;

public sealed partial class InventoryService : IInventoryManagement, IOrderStockService
{
    private readonly ElvorysaDbContext db;
    private readonly TimeProvider clock;
    public InventoryService(ElvorysaDbContext db, TimeProvider clock)
    {
        this.db = db; this.clock = clock;
    }
    private DateTimeOffset Now => clock.GetUtcNow();

    private IQueryable<InventoryRow> Rows() => db.Inventory.AsNoTracking()
        .Where(x => !x.ProductVariant.IsDeleted && !x.ProductVariant.Product.IsDeleted && !x.ProductVariant.Product.Brand.IsDeleted);
    private static IQueryable<InventoryItemDto> Project(IQueryable<InventoryRow> q) =>
        q.Select(x => new InventoryItemDto(x.ProductVariantId, x.ProductVariant.ProductId, x.ProductVariant.Sku,
            x.ProductVariant.Product.Name, x.ProductVariant.Product.Brand.Name,
            x.ProductVariant.IsActive && x.ProductVariant.Product.Status == ProductStatus.Active && x.ProductVariant.Product.Brand.IsActive,
            x.Quantity, x.ReservedQuantity, x.AvailableQuantity, x.LowStockThreshold, x.UpdatedAt));

    public async Task<PageResult<InventoryItemDto>> ListAsync(InventorySearch search, CancellationToken ct)
    {
        var q = Rows();
        if (search.BrandId.HasValue) q = q.Where(x => x.ProductVariant.Product.BrandId == search.BrandId);
        if (search.ProductId.HasValue) q = q.Where(x => x.ProductVariant.ProductId == search.ProductId);
        if (!string.IsNullOrWhiteSpace(search.Query))
        {
            var term = "%" + search.Query.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            q = q.Where(x => EF.Functions.ILike(x.ProductVariant.Sku, term, "\\") || EF.Functions.ILike(x.ProductVariant.Product.Name, term, "\\") || EF.Functions.ILike(x.ProductVariant.Product.Brand.Name, term, "\\"));
        }
        if (search.IsActive is bool active)
            q = q.Where(x => (x.ProductVariant.IsActive && x.ProductVariant.Product.Status == ProductStatus.Active && x.ProductVariant.Product.Brand.IsActive) == active);
        if (search.LowStockOnly)
            q = q.Where(x => x.ProductVariant.IsActive && x.ProductVariant.Product.Status == ProductStatus.Active && x.ProductVariant.Product.Brand.IsActive && x.AvailableQuantity <= x.LowStockThreshold);
        var total = await q.CountAsync(ct);
        var rows = await Project(q.OrderBy(x => x.ProductVariant.Sku).ThenBy(x => x.Id).Skip((search.Page - 1) * search.PageSize).Take(search.PageSize)).ToListAsync(ct);
        return new(rows, total, search.Page, search.PageSize);
    }

    public async Task<InventoryItemDto> GetAsync(Guid variantId, CancellationToken ct) =>
        await Project(Rows().Where(x => x.ProductVariantId == variantId)).SingleOrDefaultAsync(ct) ?? throw new InventoryException("Inventory not found.", 404);

    private static StockMovementDto Movement(InventoryTransaction row, string sku) => new(row.Id, row.ProductVariantId, sku,
        Enum.Parse<StockMovementType>(row.Type), row.QuantityChange, row.ReservedQuantityChange, row.PreviousQuantity, row.NewQuantity,
        row.PreviousReservedQuantity, row.NewReservedQuantity, row.ReferenceType, row.ReferenceId, row.Remarks, row.CreatedBy, row.CreatedAt);

    public async Task<PageResult<StockMovementDto>> HistoryAsync(StockHistorySearch search, CancellationToken ct)
    {
        var q = db.InventoryTransactions.AsNoTracking();
        if (search.VariantId.HasValue) q = q.Where(x => x.ProductVariantId == search.VariantId);
        if (search.Type.HasValue) { var type = search.Type.Value.ToString(); q = q.Where(x => x.Type == type); }
        if (search.From.HasValue) { var from = search.From.Value.ToUniversalTime(); q = q.Where(x => x.CreatedAt >= from); }
        if (search.To.HasValue) { var to = search.To.Value.ToUniversalTime(); q = q.Where(x => x.CreatedAt < to); }
        var total = await q.CountAsync(ct);
        var page = q.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).Skip((search.Page - 1) * search.PageSize).Take(search.PageSize);
        // Historical entries remain visible even if a catalog record is archived.
        var rows = await (from entry in page
                          join variant in db.ProductVariants.IgnoreQueryFilters().AsNoTracking() on entry.ProductVariantId equals variant.Id
                          select new { Entry = entry, variant.Sku }).ToListAsync(ct);
        var items = rows.OrderByDescending(x => x.Entry.CreatedAt).ThenByDescending(x => x.Entry.Id).Select(x => Movement(x.Entry, x.Sku)).ToArray();
        return new(items, total, search.Page, search.PageSize);
    }

    public async Task<InventoryReportDto> ReportAsync(CancellationToken ct)
    {
        var summary = await Rows().GroupBy(_ => 1).Select(g => new
        {
            Count = g.Count(),
            Active = g.Count(x => x.ProductVariant.IsActive && x.ProductVariant.Product.Status == ProductStatus.Active && x.ProductVariant.Product.Brand.IsActive),
            Total = g.Sum(x => (long)x.Quantity),
            Reserved = g.Sum(x => (long)x.ReservedQuantity),
            Available = g.Sum(x => (long)x.AvailableQuantity),
            Low = g.Count(x => x.ProductVariant.IsActive && x.ProductVariant.Product.Status == ProductStatus.Active && x.ProductVariant.Product.Brand.IsActive && x.AvailableQuantity <= x.LowStockThreshold),
            Out = g.Count(x => x.ProductVariant.IsActive && x.ProductVariant.Product.Status == ProductStatus.Active && x.ProductVariant.Product.Brand.IsActive && x.AvailableQuantity == 0),
            Cost = g.Sum(x => x.Quantity * x.ProductVariant.CostPrice),
            AvailableCost = g.Sum(x => x.AvailableQuantity * x.ProductVariant.CostPrice)
        }).SingleOrDefaultAsync(ct);
        return summary is null ? new(new(0, 0, 0, 0, 0, 0, 0), 0, 0)
            : new(new(summary.Count, summary.Active, summary.Total, summary.Reserved, summary.Available, summary.Low, summary.Out), summary.Cost, summary.AvailableCost);
    }

    // Staff summary deliberately does not expose or compute financial values.
    public async Task<InventorySummaryDto> SummaryAsync(CancellationToken ct)
    {
        var summary = await Rows().GroupBy(_ => 1).Select(g => new
        {
            Count = g.Count(),
            Active = g.Count(x => x.ProductVariant.IsActive && x.ProductVariant.Product.Status == ProductStatus.Active && x.ProductVariant.Product.Brand.IsActive),
            Total = g.Sum(x => (long)x.Quantity), Reserved = g.Sum(x => (long)x.ReservedQuantity), Available = g.Sum(x => (long)x.AvailableQuantity),
            Low = g.Count(x => x.ProductVariant.IsActive && x.ProductVariant.Product.Status == ProductStatus.Active && x.ProductVariant.Product.Brand.IsActive && x.AvailableQuantity <= x.LowStockThreshold),
            Out = g.Count(x => x.ProductVariant.IsActive && x.ProductVariant.Product.Status == ProductStatus.Active && x.ProductVariant.Product.Brand.IsActive && x.AvailableQuantity == 0)
        }).SingleOrDefaultAsync(ct);
        return summary is null ? new(0, 0, 0, 0, 0, 0, 0) : new(summary.Count, summary.Active, summary.Total, summary.Reserved, summary.Available, summary.Low, summary.Out);
    }

    public Task AcquireWriteLockAsync(CancellationToken ct) => StockWriteLock.AcquireAsync(db, ct);

    private async Task<T> Write<T>(Func<Task<T>> action, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await AcquireWriteLockAsync(ct);
        try
        {
            var result = await action();
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return result;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException p && p.SqlState is PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.CheckViolation or PostgresErrorCodes.ForeignKeyViolation)
        { throw new InventoryException("Inventory changed or conflicts with another record.", 409); }
    }

    private async Task<InventoryRow> LockInventory(Guid variantId, CancellationToken ct)
    {
        // Separate row-level lock complements the shared advisory lock.
        // Reload a previously tracked row to avoid stale values after a wait.
        var rows = await db.Inventory.FromSqlInterpolated($"SELECT * FROM inventory WHERE product_variant_id = {variantId} AND NOT is_deleted FOR UPDATE").IgnoreQueryFilters().ToListAsync(ct);
        var row = rows.SingleOrDefault() ?? throw new InventoryException("Inventory not found.", 404);
        if (db.Entry(row).State == EntityState.Unchanged) await db.Entry(row).ReloadAsync(ct);
        Require(!row.IsDeleted, "Inventory is archived.", 409);
        return row;
    }

    private void Audit(Guid? actor, string action, Guid variantId, object data) => db.UserActivityLogs.Add(new UserActivityLog
    {
        UserId = actor, Action = action, EntityName = "Inventory", EntityId = variantId, CreatedAt = Now, NewValues = JsonSerializer.Serialize(data)
    });

    private async Task<string> Sku(Guid id, bool allowArchived, CancellationToken ct)
    {
        var q = db.ProductVariants.AsNoTracking();
        if (allowArchived) q = q.IgnoreQueryFilters();
        else q = q.Where(v => !v.Product.IsDeleted);
        return await q.Where(v => v.Id == id).Select(v => v.Sku).SingleOrDefaultAsync(ct)
            ?? throw new InventoryException("SKU not found.", 404);
    }

    private async Task<InventoryTransaction?> Existing(Guid id, Guid variant, StockMovementType type, int dq, int dr, string referenceType, Guid? referenceId, string? remarks, Guid? actor, CancellationToken ct)
    {
        Require(id != Guid.Empty, "Request/event ID is required.");
        var prior = await db.InventoryTransactions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct);
        if (prior is not null)
            Require(prior.ProductVariantId == variant && prior.Type == type.ToString() && prior.QuantityChange == dq && prior.ReservedQuantityChange == dr &&
                prior.ReferenceType == referenceType && prior.ReferenceId == referenceId && prior.Remarks == remarks && prior.CreatedBy == actor,
                "Request/event ID was already used for different stock data.", 409);
        return prior;
    }

    private InventoryTransaction ApplyMovement(InventoryRow row, Guid id, StockMovementType type, int dq, int dr, string referenceType, Guid? referenceId, string? remarks, Guid? actor)
    {
        var previous = new StockBalance(row.Quantity, row.ReservedQuantity);
        var next = StockRules.Apply(previous, type, dq, dr);
        row.Quantity = next.Quantity; row.ReservedQuantity = next.Reserved; row.UpdatedAt = Now;
        var entry = new InventoryTransaction { Id = id, ProductVariantId = row.ProductVariantId, Type = type.ToString(), QuantityChange = dq, ReservedQuantityChange = dr,
            PreviousQuantity = previous.Quantity, NewQuantity = next.Quantity, PreviousReservedQuantity = previous.Reserved, NewReservedQuantity = next.Reserved,
            ReferenceType = referenceType, ReferenceId = referenceId, Remarks = remarks, CreatedBy = actor, CreatedAt = Now };
        db.InventoryTransactions.Add(entry);
        Audit(actor, "Stock" + type, row.ProductVariantId, new { TransactionId = id, QuantityChange = dq, ReservedQuantityChange = dr });
        return entry;
    }

    public Task<StockMovementDto> AdjustAsync(Guid variantId, StockAdjustmentRequest request, Guid actor, CancellationToken ct) => Write(async () =>
    {
        var delta = ManualDelta(request.Operation, request.Quantity);
        Require(!string.IsNullOrWhiteSpace(request.Remarks) && request.Remarks.Trim().Length <= 1000, "Adjustment reason is required (maximum 1000 characters).");
        var remarks = request.Remarks.Trim();
        var type = request.Operation == ManualStockOperation.Damage ? StockMovementType.Damage : StockMovementType.Adjustment;
        var reference = request.Operation.ToString();
        var prior = await Existing(request.RequestId, variantId, type, delta, 0, reference, null, remarks, actor, ct);
        if (prior is not null) return Movement(prior, await Sku(variantId, true, ct));
        var sku = await Sku(variantId, false, ct);
        var row = await LockInventory(variantId, ct);
        return Movement(ApplyMovement(row, request.RequestId, type, delta, 0, reference, null, remarks, actor), sku);
    }, ct);

    public async Task SetThresholdAsync(Guid variantId, StockThresholdRequest request, Guid actor, CancellationToken ct)
    {
        _ = await Write(async () =>
        {
            Require(request.LowStockThreshold is >= 0 and <= 1_000_000, "Invalid low-stock threshold.");
            _ = await Sku(variantId, false, ct);
            var row = await LockInventory(variantId, ct);
            if (row.LowStockThreshold == request.LowStockThreshold) return true;
            var previous = row.LowStockThreshold;
            row.LowStockThreshold = request.LowStockThreshold; row.UpdatedAt = Now;
            Audit(actor, "StockThresholdUpdated", variantId, new { PreviousThreshold = previous, Threshold = row.LowStockThreshold });
            return true;
        }, ct);
    }
}
