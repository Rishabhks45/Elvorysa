# Commerce setup and verification

## Actual store settings
Admin pages /admin/tax-settings and /admin/shipping-settings create/edit/disable real records. No arbitrary GST rate or shipping amount seeded. Obtain approved HSN/product tax rate, delivery charge and threshold from the business; assign Tax rate and HSN in product editor. Catalog selling price is tax-exclusive in this order model. Confirm tax-inclusive MRP and GST/shipping treatment before launch. Live settings are not accessible from source editing.

## Customer flow
Authenticated persistent cart and wishlist; quantity changes validate current stock, cart does not reserve stock. Multi-item checkout revalidates cart identity, lines and server totals, converts cart and reserves stock in one PostgreSQL transaction. Buy Now remains available. Guest cart/merge is not implemented. Coupon/credit checkout is not implemented.

## Fulfillment and returns
Admin/Backoffice orders: Confirmed paid -> Processing -> Packed -> Shipped (courier, AWB required; dispatch debits actual and reserved inventory) -> OutForDelivery -> Delivered. Single full shipment; external courier API, split shipments and shipment labels are outside this increment. Customer requests one delivered order line per return; Admin approves/rejects, receives and inspects. Sellable inspected goods restock once; opened/damaged items do not. Inspected approved amounts are calculated from original line value and sent to refund page. Return eligibility window and product-specific return policy need business approval; no arbitrary policy seeded. Financial refund and physical return status remain separate. Do not use against production until these flows have been tested.

## Unpaid expiry
OrderExpiry:Enabled=true and Minutes=30 (configurable 15–1440); worker scans each minute. Cancels only checkout-created Confirmed/Pending orders with no payment record, while holding the same stock lock as order/payment creation. Releases exact owned reservations. Never automatically cancels a provider-created order or uncertain creation intent because late capture is possible. These require operator reconciliation; no blanket SQL release. Cart is converted when order placed; cancellation does not restore it.

## Automated checks
Use .NET 10 SDK. Run from repo root:
    dotnet restore Elvorysa.Core.slnx
    dotnet build Elvorysa.Core.slnx --no-restore
    dotnet test Elvorysa.Core.slnx --no-build
Optional disposable PostgreSQL integration test requires ELVORYSA_TEST_DB_CONNECTION and a dedicated database named elvorysa_ci_test. It applies migrations, creates test records and uses a fake provider to exercise local database flow only. Do not point at production.

## Real Razorpay sandbox
Use isolated database, configured Test Key ID and encrypted secret plus distinct webhook secret, active shipping method and mapped tax rate, provider automatic capture, public HTTPS Test webhook URL, then set RazorpayCheckout:Enabled=true and Mode=Test. Never enable Live during testing.
1. Add a real test product with stock and correct tax/MRP; customer adds to bag and reviews quote.
2. Place order, assert inventory reservation and exact snapshot total; open Razorpay checkout and use provider-supported test payment.
3. Verify payment is Paid only after provider capture; replay signed webhook and verify no extra stock/payment movement.
4. Dispatch and deliver via admin; verify stock and tracking history.
5. Request return; approve, receive, inspect; verify sellable stock restock once; approve refund and confirm provider processed status, cumulative refund state and webhook reconciliation.
6. Place an order without initiating payment; verify automatic cancellation and reservation release after threshold. An initiated order must remain protected pending reconciliation.
7. Verify another customer cannot access order/return; backoffice cannot submit refund/change tax rates.
No real gateway call or sandbox result is implied by source changes. CI results must be inspected separately.
