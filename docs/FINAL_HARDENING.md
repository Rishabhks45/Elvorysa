# Final web/backend hardening

Mobile is untouched. Work is on a separate feature branch; no production deployment or financial feature activation.

## Deployment
Apply migrations 20261129001000_AddReturnWindow and 20261129001100_AddCancellationReview after backup and isolated migration tests. Existing orders have null return window and cancellation review values. Financial flags remain disabled by default.

## Cancellation review
A customer can request cancellation of a confirmed Razorpay order. If no provider payment intent exists, the previous atomic release/cancel path remains. If a provider payment exists, the order is held: new checkout initiation and fulfillment are blocked; provider attachment, capture and webhook reconciliation remain available. Customer may withdraw the hold from checkout/order details. Admin payment list exposes the hold and Review all attempts fetches the original gateway order and visible payment attempts, reconciles a unique capture or authorization, and does not infer terminal cancellation from failed attempts. The provider can authorize/capture late; no automatic release for started/uncertain orders and no automatic pre-dispatch refund is implemented. Support must arrange confirmed terminal resolution/refund using provider and accounting procedures. This is an escalation path, not a complete automatic cancellation engine.

## Delivery GST
Admin General settings offers an explicit accountant-approved tax-inclusive delivery policy. Its value is saved in the seller snapshot at order placement. For approved single-HSN and rate domestic orders, GST on the inclusive delivery charge is extracted as round(gross * rate / (100 + rate)); CGST/SGST or IGST follows original place of supply. The PDF lists delivery using the principal merchandise HSN, and the total remains the paid merchandise plus gross delivery. Existing order tax column remains goods-only; shipping gross includes its tax. No retroactive inference for legacy orders. Mixed HSN/rate, unapproved classification, delivery refunds, B2B, UTGST and e-invoice obligations remain accounting review items. See CGST Act section 15 and Rule 35; this implementation is not a legal certification.

## Reporting
Sales report aggregates successful original tender refund snapshots per order, including mixed refunds; wallet, loyalty and gift-card amounts are separate from gateway cash. Customer reports include internal settlements. Overview separates gross settled sales, applied/restored credits and gateway cash flow. Expired restored credits are face value, not spendable balance; gateway fees and profit are not calculated. Historical inconsistent allocations fail closed.

## Returns
Admin sets optional 1–365 day return window, snapshotted at placement. Deadline is delivered timestamp plus configured days; null preserves previous behavior. Deadline affects new requests only, not inspection/refund of an existing approved request. Business must approve the policy and confirm any statutory consumer rights before configuring it.

## Cleanup, SEO, performance
Retired UnavailableFeature and PendingModuleLayout removed; active homepage preview link and real assets retained. Public catalog/brands/collections/offers/about/help/policies get canonical metadata and Open Graph, search/filtered URLs and unresolved content use noindex. Actual crawler/browser check is required. Batched stock reservation verification and returnable item quantity aggregation eliminate per-line queries. No measured load-test claim. Test dependency updated to XML 10.0.15; null guards and xUnit analyzer warnings addressed without suppression.

## Verification
Review final GitHub CI, test migration and PostgreSQL lifecycle, actual Razorpay sandbox including late capture, approved shipping invoice PDF and credit note, browser metadata, and query latency/load tests. Refer to PRODUCTION_READINESS.md for operational checks.
