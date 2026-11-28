namespace Elvorysa.Domain.Inventory;

public sealed class InventoryTransaction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public Guid ProductVariantId { get; set; }
    public string Type { get; set; } = "";
    public int QuantityChange { get; set; }
    public int ReservedQuantityChange { get; set; }
    public int PreviousQuantity { get; set; }
    public int NewQuantity { get; set; }
    public int PreviousReservedQuantity { get; set; }
    public int NewReservedQuantity { get; set; }
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    public string? Remarks { get; set; }
    public Guid? CreatedBy { get; set; }
}
