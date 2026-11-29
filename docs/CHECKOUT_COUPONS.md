# Coupon checkout — opt-in implementation

This branch implements one manual, store-wide coupon per order. It does not implement automatic promotion selection, product/category-specific coupons, bundles, wallet, gift-card or loyalty tender, fully discounted free items, or GST invoice issuance.

## Configuration

The coupon feature is off by default. In an isolated development/test database, after a successful build, integration tests and Razorpay sandbox checkout/refund tests, set `RazorpayCheckout:CouponsEnabled` to true (environment variable `RazorpayCheckout__CouponsEnabled`). Existing online checkout configuration and webhook verification remain required. Do not use a shared production database for test payments: coupon counters are not separated by gateway mode. Do not enable live redemption until tests pass and tax/refund policies are approved.

## Rules

- Authenticated customer quote; active code, validity dates, minimum merchandise subtotal, maximum discount, total and per-customer limits are validated server-side.
- Discount allocated over pre-tax merchandise line amounts, stable variant order, rounded to paise. Line tax calculated after discount using existing tax configuration. Existing free-shipping threshold remains based on pre-discount subtotal.
- A placement recalculates the quote while holding the existing stock-write lock. Coupon usage and order/stock reservation commit in the same transaction. Existing idempotent order ID is retained.
- Cancelled orders do not consume usage capacity; refunded orders do. The register displays historical recorded usages, including cancelled reservations.
- Used coupons retain original terms; an admin may deactivate them. Unused coupons can be edited or archived.
- Refunds use persisted discounted line totals, not current prices. Coupon-only orders must reconcile order totals, discount snapshots and recorded usage. Partial return slices distribute paise across inspected returns; shipping is not automatically refunded. Mixed tender stays blocked.
- Razorpay minimum payable amount remains INR 1. A coupon creating zero-value return units is rejected.

## Verification checklist (not yet executed)

1. Restore, build and test Elvorysa.Core.slnx.
2. With isolated PostgreSQL, create fixed and percentage coupons and validate inactive/expired/minimum/cap cases.
3. Quote, place, retry same order ID, and race two customers for the final use.
4. Expire an unstarted unpaid order and confirm usage capacity is released without deleting history.
5. Capture sandbox payment; check gateway amount equals the discounted total.
6. Inspect and refund split quantities; reconcile total refunded with paid line total, duplicate callback/recovery and gateway payment balance.
7. Disable the feature and verify new coupon quotes are blocked but existing order/refund flows remain available.
8. Confirm tax treatment and shipping refund policy with the business/accounting owner before live activation.
