namespace Elvorysa.Contracts;

public enum StockMovementType { Opening = 1, Reserve, Release, Dispatch, Return, Damage, Adjustment }
public enum ManualStockOperation { StockIn = 1, StockOut, Adjustment, Damage }
public sealed record InventorySearch(string? Query = null, Guid? BrandId = null, Guid? ProductId = null, bool LowStockOnly = false, bool? IsActive = null, int Page = 1, int PageSize = 24);
public sealed record StockHistorySearch(Guid? VariantId = null, StockMovementType? Type = null, DateTimeOffset? From = null, DateTimeOffset? To = null, int Page = 1, int PageSize = 50);
public sealed record InventoryItemDto(Guid VariantId, Guid ProductId, string Sku, string ProductName, string BrandName, bool IsActive, int Quantity, int ReservedQuantity, int AvailableQuantity, int LowStockThreshold, DateTimeOffset? UpdatedAt)
{
    public bool IsLowStock => IsActive && AvailableQuantity <= LowStockThreshold;
    public bool IsOutOfStock => IsActive && AvailableQuantity == 0;
}
public sealed record StockAdjustmentRequest(Guid RequestId, ManualStockOperation Operation, int Quantity, string Remarks);
public sealed record StockThresholdRequest(int LowStockThreshold);
public sealed record StockMovementDto(Guid Id, Guid VariantId, string Sku, StockMovementType Type, int QuantityChange, int ReservedQuantityChange, int PreviousQuantity, int NewQuantity, int PreviousReservedQuantity, int NewReservedQuantity, string? ReferenceType, Guid? ReferenceId, string? Remarks, Guid? CreatedBy, DateTimeOffset CreatedAt)
{
    public int AvailableAfter => NewQuantity - NewReservedQuantity;
}
public sealed record InventorySummaryDto(int SkuCount, int ActiveSkuCount, long TotalQuantity, long ReservedQuantity, long AvailableQuantity, int LowStockCount, int OutOfStockCount);
public sealed record InventoryReportDto(InventorySummaryDto Summary, decimal CostValue, decimal AvailableCostValue);
