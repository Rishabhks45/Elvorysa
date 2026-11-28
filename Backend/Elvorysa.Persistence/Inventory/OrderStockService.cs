using Elvorysa.Application.Inventory;
using Elvorysa.Contracts;
using Elvorysa.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using static Elvorysa.Application.Inventory.StockRules;

namespace Elvorysa.Persistence.Inventory;

public sealed partial class InventoryService
{
    public Task ReserveAsync(Guid orderItemId, Guid eventId, Guid? actor, CancellationToken ct) =>
        OrderMovement(orderItemId, eventId, StockMovementType.Reserve, null, actor, ct);
    public Task ReleaseAsync(Guid orderItemId, int quantity, Guid eventId, Guid? actor, CancellationToken ct) =>
        OrderMovement(orderItemId, eventId, StockMovementType.Release, quantity, actor, ct);
    public Task DispatchAsync(Guid orderItemId, int quantity, Guid eventId, Guid? actor, CancellationToken ct) =>
        OrderMovement(orderItemId, eventId, StockMovementType.Dispatch, quantity, actor, ct);

    private async Task OrderMovement(Guid orderItemId, Guid eventId, StockMovementType type, int? requestedQuantity, Guid? actor, CancellationToken ct)
    {
        await AcquireWriteLockAsync(ct);
        var item = await db.OrderItems.AsNoTracking().SingleOrDefaultAsync(x => x.Id == orderItemId, ct)
            ?? throw new InventoryException("Order item not found.", 404);
        var qty = requestedQuantity ?? item.Quantity;
        Require(qty > 0 && qty <= item.Quantity, "Invalid order stock quantity.");
        var dq = type == StockMovementType.Dispatch ? -qty : 0;
        var dr = type == StockMovementType.Reserve ? qty : -qty;
        if (await Existing(eventId, item.ProductVariantId, type, dq, dr, "OrderItem", item.Id, null, actor, ct) is not null) return;

        var order = await db.Orders.AsNoTracking().SingleAsync(x => x.Id == item.OrderId, ct);
        var history = db.InventoryTransactions.AsNoTracking().Where(x => x.ReferenceType == "OrderItem" && x.ReferenceId == item.Id && x.ProductVariantId == item.ProductVariantId);
        var outstanding = await history.SumAsync(x => (long)x.ReservedQuantityChange, ct);
        if (type == StockMovementType.Reserve)
        {
            Require(order.OrderStatus == "Pending", "Reserve stock only when confirming a pending order.", 409);
            Require(!await history.AnyAsync(x => x.Type == "Reserve", ct), "Order item already reserved.", 409);
            Require(await db.ProductVariants.AnyAsync(v => v.Id == item.ProductVariantId && v.IsActive && v.Product.Status == ProductStatus.Active && v.Product.Brand.IsActive, ct), "SKU is not sellable.", 409);
        }
        else
        {
            Require(order.OrderStatus is "Confirmed" or "Processing" or "Packed" or "Shipped", "Order status does not allow stock release or dispatch.", 409);
            Require(outstanding >= qty, "This order item does not own enough reserved stock.", 409);
        }
        var row = await LockInventory(item.ProductVariantId, ct);
        ApplyMovement(row, eventId, type, dq, dr, "OrderItem", item.Id, null, actor);
        // Flush for subsequent calls in this SAME transaction (no commit).
        // The order handler must roll back on any exception and update status
        // in the same transaction, after all stock calls complete.
        await db.SaveChangesAsync(ct);
    }

    public async Task RestockReturnAsync(Guid returnItemId, Guid eventId, Guid? actor, CancellationToken ct)
    {
        await AcquireWriteLockAsync(ct);
        var item = await db.ReturnItems.AsNoTracking().SingleOrDefaultAsync(x => x.Id == returnItemId, ct)
            ?? throw new InventoryException("Return item not found.", 404);
        var orderItem = await db.OrderItems.AsNoTracking().SingleAsync(x => x.Id == item.OrderItemId, ct);
        if (await Existing(eventId, orderItem.ProductVariantId, StockMovementType.Return, item.Quantity, 0, "ReturnItem", item.Id, null, actor, ct) is not null) return;

        var request = await db.ReturnRequests.AsNoTracking().SingleAsync(x => x.Id == item.ReturnRequestId, ct);
        var order = await db.Orders.AsNoTracking().SingleAsync(x => x.Id == orderItem.OrderId, ct);
        Require(request.OrderId == orderItem.OrderId && request.ApprovedAt.HasValue && request.ApprovedBy.HasValue &&
            request.Status == "Inspected" && item.Status == "Inspected" && item.Restock && item.Condition == "Sellable" &&
            (order.OrderStatus is "Delivered" or "PartiallyReturned"), "Only approved, inspected sellable returns can be restocked.", 409);
        Require(item.Quantity > 0 && item.Quantity <= orderItem.Quantity, "Invalid return quantity.");
        Require(!await db.InventoryTransactions.AnyAsync(x => x.Type == "Return" && x.ReferenceType == "ReturnItem" && x.ReferenceId == item.Id, ct), "Return item already restocked.", 409);

        var dispatched = -await db.InventoryTransactions.Where(x => x.Type == "Dispatch" && x.ReferenceType == "OrderItem" && x.ReferenceId == orderItem.Id && x.ProductVariantId == orderItem.ProductVariantId).SumAsync(x => (long)x.QuantityChange, ct);
        var returned = await (from movement in db.InventoryTransactions
                              join ri in db.ReturnItems on movement.ReferenceId equals (Guid?)ri.Id
                              where movement.Type == "Return" && movement.ReferenceType == "ReturnItem" && ri.OrderItemId == orderItem.Id && movement.ProductVariantId == orderItem.ProductVariantId
                              select (long)movement.QuantityChange).SumAsync(ct);
        Require(returned + item.Quantity <= dispatched, "Return exceeds dispatched quantity remaining.", 409);
        var row = await LockInventory(orderItem.ProductVariantId, ct);
        ApplyMovement(row, eventId, StockMovementType.Return, item.Quantity, 0, "ReturnItem", item.Id, null, actor);
        await db.SaveChangesAsync(ct);
    }
}
