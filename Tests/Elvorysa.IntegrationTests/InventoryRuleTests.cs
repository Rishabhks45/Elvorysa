using Elvorysa.Application.Inventory;
using Elvorysa.Contracts;
using Xunit;

namespace Elvorysa.IntegrationTests;

public sealed class InventoryRuleTests
{
    [Fact]
    public void FullOrderLifecyclePreservesStockArithmetic()
    {
        var opening = StockRules.Apply(new StockBalance(0, 0), StockMovementType.Opening, 100, 0);
        var reserved = StockRules.Apply(opening, StockMovementType.Reserve, 0, 20);
        Assert.Equal(new StockBalance(100, 20), reserved);
        Assert.Equal(80, reserved.Available);
        var dispatched = StockRules.Apply(reserved, StockMovementType.Dispatch, -12, -12);
        Assert.Equal(new StockBalance(88, 8), dispatched);
        Assert.Equal(80, dispatched.Available);
        var released = StockRules.Apply(dispatched, StockMovementType.Release, 0, -8);
        var returned = StockRules.Apply(released, StockMovementType.Return, 3, 0);
        Assert.Equal(new StockBalance(91, 0), returned);
    }
    [Theory]
    [InlineData(StockMovementType.Reserve, 0, 6)]
    [InlineData(StockMovementType.Release, 0, -6)]
    [InlineData(StockMovementType.Dispatch, -6, -6)]
    [InlineData(StockMovementType.Adjustment, -6, 0)]
    [InlineData(StockMovementType.Damage, -6, 0)]
    public void RejectsInsufficientStock(StockMovementType type, int dq, int dr)
    {
        var ex = Assert.Throws<InventoryException>(() => StockRules.Apply(new StockBalance(10, 5), type, dq, dr));
        Assert.Equal(409, ex.Status);
    }
    [Fact] public void RejectsDispatchWithoutReservedDeduction() => Assert.Throws<InventoryException>(() => StockRules.Apply(new StockBalance(10, 5), StockMovementType.Dispatch, -2, 0));
    [Fact] public void RejectsOverflow() => Assert.Throws<InventoryException>(() => StockRules.Apply(new StockBalance(int.MaxValue, 0), StockMovementType.Adjustment, 1, 0));
    [Theory]
    [InlineData(ManualStockOperation.StockIn, 10, 10)]
    [InlineData(ManualStockOperation.StockOut, 10, -10)]
    [InlineData(ManualStockOperation.Damage, 10, -10)]
    [InlineData(ManualStockOperation.Adjustment, -10, -10)]
    public void ManualOperationsUseExpectedSign(ManualStockOperation operation, int amount, int expected) => Assert.Equal(expected, StockRules.ManualDelta(operation, amount));
    [Fact] public void RejectsInvalidManualAmount() => Assert.Throws<InventoryException>(() => StockRules.ManualDelta(ManualStockOperation.StockIn, -1));
    [Fact]
    public async Task RequiresAdjustmentReasonAndRequestId()
    {
        var result = await new StockAdjustmentValidator().ValidateAsync(new StockAdjustmentRequest(Guid.Empty, ManualStockOperation.StockIn, 1, ""));
        Assert.False(result.IsValid);
    }
    [Fact]
    public async Task RejectsInvertedHistoryDateRange()
    {
        var now = DateTimeOffset.UtcNow;
        var result = await new StockHistorySearchValidator().ValidateAsync(new StockHistorySearch(From: now, To: now.AddDays(-1)));
        Assert.False(result.IsValid);
    }
}
