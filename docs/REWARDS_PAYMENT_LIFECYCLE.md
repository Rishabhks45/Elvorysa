# Rewards payment lifecycle — staged mixed tender

## Scope
This branch connects wallet and recipient-bound promotional gift cards to checkout, with a mandatory online payment of at least INR 1. Loyalty checkout redemption and automated earning are NOT implemented. Existing manual loyalty credit/debit now uses point lots and optional expiry.

## Deployment
Apply migrations 20261129000700_AddReturnTenderSnapshot and 20261129000800_AddLoyaltyPointLots after all prior migrations, backup and successful isolated database tests. RazorpayCheckout:WalletRedemptionEnabled and RazorpayCheckout:GiftCardRedemptionEnabled default false. RewardsEngine:LoyaltyAdjustmentExpiryDays defaults null (no expiry for new manual credits); set 1–1825 only after policy approval. RewardsEngine:ExpiryWorkerEnabled defaults true. Existing balances are preserved as nonexpiring opening lots on first adjustment, not invented historical earnings. Expiry scans every five minutes; due lots are excluded from FIFO deductions even before the next scan.

## Reservation and reconciliation
- Checkout validates wallet ownership/balance and the issued gift code hash, recipient, status and expiry. Only cards with matching Issue ledger records qualify. Gift codes are never put in persisted order snapshots. Do not enable request-body logging on checkout.
- Under the stock-write transaction lock, debit available balances once, save ledger entries, order tender allocation with source IDs and mode, and reserve stock. All either commit or roll back.
- GrandTotal remains the gateway payable, not total merchandise value; the original payable before rewards is GrandTotal + Wallet + GiftCardAmount. Gateway capture verifies reservations and mode; no second debit. The order status records consumption.
- Customer cancellation and existing expiry worker only release orders with no gateway payment row. A failed attempt is not a terminal gateway order. Started or uncertain payments keep reservations until separately verified and resolved. Do not manually release uncertain payments.
- Gift restoration retains the original expiry; expired credit is recorded but not spendable. No paid gift-card purchase, transfer or replacement workflow is included.
- Never share a database between Test and Live. Existing reward balances are not mode-specific.

## Refunds
Allocate gateway, wallet and gift card amounts to each order line plus shipping, preserving at least one gateway paise per purchased unit. Each inspected return freezes the cumulative per-tender slice. Submission sends only gateway portion to Razorpay, while internal balances restore exactly once on verified successful provider refund in the same database transaction. Failed or uncertain provider refunds do not restore internal credit. Refund.Amount is gateway-only; refund DTO total includes the saved internal portions. Finance captured/refunded totals remain gateway cash flow, not total sales value. Automatic shipping refund is not supported. GST invoice issuance for mixed tender remains blocked pending accounting changes. Validate provider minimum refund amount and rounding policy before enabling.

## Verification required (not executed)
- Restore/build/test; migration forward and backward in isolated PostgreSQL.
- Race orders for same wallet/card, duplicate order requests, concurrent cancellation vs payment initiation, and duplicate payment capture.
- Verify gift ownership, expiry boundary, zero balance, invalid secret, restoration after expiry.
- Test customer cancellation ownership and automatic expiry; gateway failure and uncertain intent remain held.
- Test partial returns in different sequences, one-paise rounding, provider refund rejection, timeout, duplicate refund webhooks, and balance reconciliation.
- Test lot expiry, FIFO, opening balance preservation, replay of admin adjustment and concurrent expiry/deduction.
- Verify customer checkout and admin refund UI, invoice/report behavior, and Razorpay sandbox before enabling. Implement automatic earning, rate and integer point restoration policy, loyalty redemption, post-initiation safe cancellation and mixed-tender GST invoices before declaring the full rewards lifecycle complete.
