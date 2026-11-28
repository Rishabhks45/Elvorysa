using Elvorysa.Contracts;
using FluentValidation;

namespace Elvorysa.Application.Inventory;

public sealed class InventoryException(string message, int status = 400) : Exception(message)
{
    public int Status { get; } = status;
}

public readonly record struct StockBalance(int Quantity, int Reserved)
{
    public int Available => Quantity - Reserved;
}
public static class StockRules
{
    public static void Require(bool condition, string message, int status = 400)
    {
        if (!condition) throw new InventoryException(message, status);
    }

    public static int ManualDelta(ManualStockOperation operation, int quantity)
    {
        Require(Enum.IsDefined(operation), "Invalid stock operation.");
        Require(quantity != 0 && quantity >= -1_000_000 && quantity <= 1_000_000, "Quantity must be non-zero and within 1,000,000 units.");
        Require(operation == ManualStockOperation.Adjustment || quantity > 0, "Enter a positive quantity for stock in, stock out or damage.");
        return operation is ManualStockOperation.StockOut or ManualStockOperation.Damage ? -quantity : quantity;
    }

    public static StockBalance Apply(StockBalance old, StockMovementType type, int quantityDelta, int reservedDelta)
    {
        Require(old.Quantity >= 0 && old.Reserved >= 0 && old.Reserved <= old.Quantity, "Current inventory is inconsistent.", 409);
        bool valid = type switch
        {
            StockMovementType.Opening => old.Quantity == 0 && old.Reserved == 0 && quantityDelta > 0 && reservedDelta == 0,
            StockMovementType.Reserve => quantityDelta == 0 && reservedDelta > 0,
            StockMovementType.Release => quantityDelta == 0 && reservedDelta < 0,
            StockMovementType.Dispatch => quantityDelta < 0 && reservedDelta == quantityDelta,
            StockMovementType.Return => quantityDelta > 0 && reservedDelta == 0,
            StockMovementType.Damage => quantityDelta < 0 && reservedDelta == 0,
            StockMovementType.Adjustment => quantityDelta != 0 && reservedDelta == 0,
            _ => false
        };
        Require(valid, "Invalid stock movement.");
        long q = (long)old.Quantity + quantityDelta, r = (long)old.Reserved + reservedDelta;
        Require(q >= 0 && q <= int.MaxValue && r >= 0 && r <= q, "Insufficient available/reserved inventory or quantity overflow.", 409);
        return new((int)q, (int)r);
    }
}

public sealed class InventorySearchValidator : AbstractValidator<InventorySearch>
{
    public InventorySearchValidator()
    {
        RuleFor(x => x.Query).MaximumLength(200);
        RuleFor(x => x.Page).InclusiveBetween(1, 10000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}
public sealed class StockHistorySearchValidator : AbstractValidator<StockHistorySearch>
{
    public StockHistorySearchValidator()
    {
        RuleFor(x => x.Type).Must(x => !x.HasValue || Enum.IsDefined(x.Value));
        RuleFor(x => x.Page).InclusiveBetween(1, 10000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x).Must(x => !x.From.HasValue || !x.To.HasValue || x.From.Value < x.To.Value).WithMessage("From must precede To.");
    }
}
public sealed class StockAdjustmentValidator : AbstractValidator<StockAdjustmentRequest>
{
    public StockAdjustmentValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty();
        RuleFor(x => x.Operation).IsInEnum();
        RuleFor(x => x.Quantity).InclusiveBetween(-1_000_000, 1_000_000).NotEqual(0);
        RuleFor(x => x.Quantity).GreaterThan(0).When(x => x.Operation != ManualStockOperation.Adjustment);
        RuleFor(x => x.Remarks).NotEmpty().MaximumLength(1000);
    }
}
public sealed class StockThresholdValidator : AbstractValidator<StockThresholdRequest>
{
    public StockThresholdValidator() => RuleFor(x => x.LowStockThreshold).InclusiveBetween(0, 1_000_000);
}
