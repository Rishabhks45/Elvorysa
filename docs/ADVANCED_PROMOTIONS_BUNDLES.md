# Advanced promotions and component bundle checkout

## Configuration and deployment

Apply migration `20261129000500_AddPromotionRules` after a successful build and migration test on an isolated PostgreSQL database. It adds automatic, minimum quantity, buy/get quantities to coupons, bundle_price to product_bundles and bundle_snapshot to orders. Existing coupons keep manual behavior.

Feature flags default to false: `RazorpayCheckout:CouponsEnabled`, `AutomaticPromotionsEnabled`, `BundlesEnabled`. Automatic promotions require both coupon and automatic flags. Enable only in an isolated test database after regression tests; never mix test and live coupon usage in the same database. Existing payment credential/webhook requirements still apply.

## Rules

- One discount per order. A manually entered code overrides automatic selection; without a code the eligible automatic offer with greatest tax-inclusive saving wins. Equal savings use code ordering. No stacking. Maximum 100 active candidate promotions.
- Product/category scope uses union of directly assigned active category memberships and selected product IDs. Empty scope means store-wide; minimum quantity and subtotal refer only to eligible items. Existing fixed/percentage discount, maximum cap, validity, global/per-customer limits and transactional coupon usages remain in force.
- Buy X Get Y is same-SKU only: the customer must add all units. Reward applies to complete groups; no free gift SKU is inserted. Use Percentage 100 with both buy/get quantities. Cap may reduce the reward. Discount is spread across the original line, so partial refunds use its average paid value, not an arbitrary free-unit policy. Offers cannot create zero-value return units.
- Public Offers lists scheduled automatic campaigns and published bundles with conditional offer badges. It does not promise personal eligibility or final price; checkout recalculates current stock, tax, coupon limits and price. Ordinary product cards retain their existing catalog/MRP prices; no universal per-product automatic sale price is advertised.
- A bundle is published separately through the Offers page; its parent catalog product stays inactive. Bundle price is pre-tax per set, no higher than current component subtotal. Each component must be a sellable non-bundle SKU. Maximum 20 units per component per order, 50 distinct components. Capacity is the bottleneck of available component stock and the per-order limit.
- Direct bundle checkout cannot mix with shopping cart items, manual or automatic coupons, or rewards. The server expands the bundle into real component order lines, validates stock and taxes, allocates the price discount proportionally, and reserves each component in the existing atomic order transaction. A quote snapshot must match bundle identity, composition, name and price at placement. Existing payment, expiry, dispatch and restock machinery operates on the component lines.
- The historical order stores the bundle ID, name, set quantity, price and component quantities in bundle_snapshot. Returns are per component (not all-or-nothing). Refunds use saved allocated line amounts including tax and cumulative paise allocation. Reconciliation checks saved bundle composition, totals and line allocations before submission. Mixed tender and automatic shipping refunds remain unsupported. GST invoice restrictions and statutory credit-note limitations remain unchanged.

## Verification required (not executed)

- Build and test all applications; apply/roll back migration with controlled data.
- Exercise scope changes, reactivation and used-term immutability; validate minimum/cap, expiry, usage races, best offer, manual override, zero-value handling, disabled flags.
- Confirm storefront offers, admin edits, direct bundle checkout and component capacity.
- Race bundle purchases against normal SKU orders; verify cancellation releases every component; verify dispatch deducts actual components without parent stock.
- Change bundle price or composition between quote/place; verify rejection; change definition after placement; verify historical returns and refunds unaffected.
- Test split component returns, duplicate payment/refund webhooks, exact paise reconciliation, mixed tax rates, invoice PDF and notification compatibility.
- Verify pricing, free-item tax and partial-return policies with business/accounting owner before enabling production.
