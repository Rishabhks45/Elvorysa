# ELVORYSA inventory API

Implemented against existing inventory and inventory_transactions tables. No new database migration or warehouse/batch tracking. Apply and verify the initial schema before use.

## Routes

Base: /api/v1/admin/inventory. All require StaffOnly; valuation additionally requires AdminOnly. Use a bearer access token.

| Method | Path | Function |
|---|---|---|
| GET | / | SKU-wise stock, search, pagination and filters |
| GET | /{variantId} | Single SKU stock detail |
| GET | /low-stock | Active sellable SKUs at/below threshold |
| GET | /summary | Quantity and SKU totals, without costs |
| GET | /transactions | Paginated ledger including archived SKU history |
| GET | /reports/valuation | Admin-only current inventory cost value |
| POST | /{variantId}/adjustments | Manual stock in/out, signed adjustment, damage |
| PUT | /{variantId}/threshold | Configure low-stock threshold |

List filters: q (SKU/product/brand name), brandId, productId, lowStockOnly, isActive, page, pageSize. Default page size 24, max 100. isActive means variant active + active product status + active brand. Inactive/draft nonarchived SKUs included unless filtered. Low stock and out of stock count only sellable SKUs; zero stock may overlap low stock. Quantity totals include inactive nonarchived SKUs. Valuation uses current SKU cost price, not FIFO, accounting or realized inventory cost.

History filters: variantId, type (Opening=1, Reserve=2, Release=3, Dispatch=4, Return=5, Damage=6, Adjustment=7), from inclusive, to exclusive (ISO-8601 UTC dates), page, pageSize. Default 50, max 100. Stock in/out are stored as Adjustment type with StockIn/StockOut reference type. Every ledger row contains physical/reserved deltas, before/after values, timestamp, actor and reference. Archived variants remain visible in history.

## Manual stock change

```json
{
  "requestId": "11111111-1111-4111-8111-111111111111",
  "operation": 1,
  "quantity": 20,
  "remarks": "Supplier delivery received"
}
```

Operation: StockIn=1, StockOut=2, Adjustment=3, Damage=4. StockIn/Out/Damage require a positive amount; Adjustment accepts positive or negative nonzero delta. Quantity is a delta, not the final count. Max absolute manual delta 1,000,000. Reason required (max 1000 characters). Generate a fresh request UUID per user action; on a network retry resend the same UUID and exactly the same actor, variant and payload. The request UUID is the ledger primary key; same request returns the original movement without applying again, conflicting reuse returns 409. No manual stock command may consume reserved quantity. Negative quantity and integer overflow are rejected. Stock ledger and audit updates commit atomically. No edit/delete ledger API.

Threshold body: { "lowStockThreshold": 10 }. Range 0-1,000,000. Low-stock alerts are read-time flags/listings only; email/push notifications or scheduled checks are not implemented. Opening quantity is handled by catalog creation, not a public adjustment operation.

## Stock lifecycle / future order integration

Available = Quantity - ReservedQuantity.

| Action | Physical quantity | Reserved quantity |
|---|---:|---:|
| Opening / stock in | +n | 0 |
| Stock out / damage | -n | 0 |
| Reserve at confirmation | 0 | +n |
| Release on cancellation | 0 | -n |
| Dispatch | -n | -n |
| Inspected sellable return | +n | 0 |

IOrderStockService exposes AcquireWriteLockAsync, ReserveAsync, ReleaseAsync, DispatchAsync and RestockReturnAsync to future application services. These are internal operations, not HTTP endpoints. Order handler MUST start a transaction on the same scoped DbContext, acquire the shared stock/catalog lock BEFORE reading/mutating order state, use a stable unique event UUID per line operation, call the stock methods while the previous order/return status is still persisted, then save business status/history and commit. Roll back the entire transaction on ANY exception; stock methods flush changes but never commit. Do not use a stale DbContext or attach unsaved inventory changes. All stock-affecting catalog, inventory and future order code must follow this lock protocol.

Reserve reads the persisted order item and requires Pending order, sellable SKU and one full reservation per line. Release/dispatch require sufficient outstanding reserved stock belonging to that order item; partial quantities supported. The order workflow is responsible for shipment/cancellation ownership, payment eligibility, status transitions, and complete allocation of lines. Restock reads persisted return/line/order, requires approved inspected sellable item with Restock=true and Delivered/PartiallyReturned order, and caps cumulative restored units by actual dispatched units. A return item cannot be restored twice. Unsellable returns do not increase stock. Future return workflow is responsible for cumulative total return/refund limits including unsellable items. Product archival is blocked for products with order history; deactivate instead, preserving return eligibility. Actual order/return handlers and customer flows remain pending.

Concurrency: shared PostgreSQL transaction advisory lock (721948563, same as catalog) plus inventory row FOR UPDATE. This serializes writers for the initial single-seller system; not a distributed multi-warehouse design. All application writers must respect lock order. Direct SQL/external writers bypass the application protocol. No additional DB schema changes. Ledger PK and checks are existing constraints.

## Validation

Added tests for stock arithmetic, insufficient stock, reserve/dispatch/release/return deltas, invalid quantity/reason/date range, and endpoint authorization. Auth endpoint tests use an auth double. Test source is not executed. Run dotnet build Elvorysa.Core.slnx and dotnet test Elvorysa.Core.slnx after restoring packages. On a disposable migrated PostgreSQL database additionally test simultaneous adjustments, duplicate request IDs, order-line reservation isolation, partial dispatch/cancellation, invalid return and duplicate restock, lock rollback and archived history. Verify reporting SQL translation and role boundaries. No runtime, DB or browser testing was performed in authoring environment.

Shared InventoryAdminApiClient registered in Web server, WASM and MAUI. Existing UI remains demo data; integrate Inventory, LowStock, StockTransactions and reports screens later.
