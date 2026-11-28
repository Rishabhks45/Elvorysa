using Elvorysa.Contracts;
using MediatR;

namespace Elvorysa.Application.Inventory;

public interface IInventoryManagement
{
    Task<PageResult<InventoryItemDto>> ListAsync(InventorySearch search, CancellationToken ct);
    Task<InventoryItemDto> GetAsync(Guid variantId, CancellationToken ct);
    Task<PageResult<StockMovementDto>> HistoryAsync(StockHistorySearch search, CancellationToken ct);
    Task<InventorySummaryDto> SummaryAsync(CancellationToken ct);
    Task<InventoryReportDto> ReportAsync(CancellationToken ct);
    Task<StockMovementDto> AdjustAsync(Guid variantId, StockAdjustmentRequest request, Guid actor, CancellationToken ct);
    Task SetThresholdAsync(Guid variantId, StockThresholdRequest request, Guid actor, CancellationToken ct);
}

// Not exposed as arbitrary staff/customer HTTP stock mutations. Order/return
// handlers must call these in their OWN database transaction, after acquiring
// the shared stock/catalog lock, and commit business status and ledger together.
public interface IOrderStockService
{
    Task AcquireWriteLockAsync(CancellationToken ct);
    Task ReserveAsync(Guid orderItemId, Guid eventId, Guid? actor, CancellationToken ct);
    Task ReleaseAsync(Guid orderItemId, int quantity, Guid eventId, Guid? actor, CancellationToken ct);
    Task DispatchAsync(Guid orderItemId, int quantity, Guid eventId, Guid? actor, CancellationToken ct);
    Task RestockReturnAsync(Guid returnItemId, Guid eventId, Guid? actor, CancellationToken ct);
}

public sealed record ListInventoryQuery(InventorySearch Search) : IRequest<PageResult<InventoryItemDto>>;
public sealed record GetInventoryQuery(Guid VariantId) : IRequest<InventoryItemDto>;
public sealed record StockHistoryQuery(StockHistorySearch Search) : IRequest<PageResult<StockMovementDto>>;
public sealed record InventorySummaryQuery() : IRequest<InventorySummaryDto>;
public sealed record InventoryReportQuery() : IRequest<InventoryReportDto>;
public sealed record AdjustStockCommand(Guid VariantId, StockAdjustmentRequest Request, Guid Actor) : IRequest<StockMovementDto>;
public sealed record SetStockThresholdCommand(Guid VariantId, StockThresholdRequest Request, Guid Actor) : IRequest;

public sealed class InventoryHandlers(IInventoryManagement inventory) :
    IRequestHandler<ListInventoryQuery, PageResult<InventoryItemDto>>,
    IRequestHandler<GetInventoryQuery, InventoryItemDto>,
    IRequestHandler<StockHistoryQuery, PageResult<StockMovementDto>>,
    IRequestHandler<InventorySummaryQuery, InventorySummaryDto>,
    IRequestHandler<InventoryReportQuery, InventoryReportDto>,
    IRequestHandler<AdjustStockCommand, StockMovementDto>,
    IRequestHandler<SetStockThresholdCommand>
{
    public Task<PageResult<InventoryItemDto>> Handle(ListInventoryQuery x, CancellationToken ct) => inventory.ListAsync(x.Search, ct);
    public Task<InventoryItemDto> Handle(GetInventoryQuery x, CancellationToken ct) => inventory.GetAsync(x.VariantId, ct);
    public Task<PageResult<StockMovementDto>> Handle(StockHistoryQuery x, CancellationToken ct) => inventory.HistoryAsync(x.Search, ct);
    public Task<InventorySummaryDto> Handle(InventorySummaryQuery x, CancellationToken ct) => inventory.SummaryAsync(ct);
    public Task<InventoryReportDto> Handle(InventoryReportQuery x, CancellationToken ct) => inventory.ReportAsync(ct);
    public Task<StockMovementDto> Handle(AdjustStockCommand x, CancellationToken ct) => inventory.AdjustAsync(x.VariantId, x.Request, x.Actor, ct);
    public Task Handle(SetStockThresholdCommand x, CancellationToken ct) => inventory.SetThresholdAsync(x.VariantId, x.Request, x.Actor, ct);
}
