# Rewards engine — staged implementation

Branch extends advanced promotions. This is not a complete mixed-payment implementation.

## Implemented

- Admin-only customer rewards screen with wallet balance, audited credit/debit, existing points adjustments, and promotional gift card issuance.
- Existing wallet ledger uses signed amounts, post-transaction balances, unique request keys, a transaction lock and nonnegative balance validation. Repeated identical adjustment requests do not move funds twice.
- Gift card issuance is promotional only, not a paid purchase. A selected customer receives an Issue ledger entry, the card has explicit amount/expiry, a 256-bit random bearer code is returned once, and only its SHA-256 digest is saved. No code is returned by the gift card register or history endpoints. The activity log records the recipient and business reason. A lost issuance response cannot recover the code; investigate the recorded card before issuing another. Do not distribute cards for live use until redemption and replacement/cancellation workflows are tested.
- Customer reward history is scoped to the signed-in customer. Admin adjustment reasons and actor IDs are excluded from customer history.
- Deterministic paise allocation helpers split the original payable line amounts and shipping between gateway, wallet, loyalty and gift cards; refund allocation respects original tender balances and previously reserved refunds.
- New gateway-only checkout orders persist a versioned tender-allocation plan per order item and shipping. Refund intents persist gateway-only allocation from approved return lines. These snapshots do not establish capture or settlement; existing payment/refund status remains authoritative. Historical orders are not backfilled. Existing coupon, bundle and payment behavior is preserved.
- Explicit loyalty earn/redemption calculation helpers require business-supplied rates; no automatic earning or expiry is scheduled.

## Configuration

Apply migration `20261129000600_AddRewardTenderSnapshots` before running the upgraded API, after backup and an isolated migration test. New columns are nullable JSONB fields on orders and refunds. Existing six rewards tables are reused.

Both flags default to false:
`RewardsEngine:WalletAdjustmentsEnabled`
`RewardsEngine:GiftCardIssuanceEnabled`

Enable only in an isolated database for testing. Do not issue real balances or distribute codes until the remaining lifecycle and business policies are approved. This phase does not accept customer deposits, paid gift card purchases, cash withdrawal, or real checkout redemption.

## Remaining activation requirements

1. Define loyalty earning rate, minimum redemption, value per point, expiry and return/reversal policy. Implement lot-level FIFO accounting, including expired lots and refund restoration.
2. Implement reservation, capture and release of wallet/points/card tenders in the same order/stock transaction. Persist source account/card identity and points consumed, not only monetary equivalents. Support minimum gateway payment, fully funded orders if approved, and mode isolation.
3. Reconcile cancellations, stale pending payments, provider timeouts, verified capture, refunds in flight, failed refunds, duplicate callbacks and historical point conversion. Restore only the original funding sources, with explicit expired-credit policy. Never send the full merchandise refund to the gateway when only part was paid there.
4. Integrate invoice taxable value versus payment tender, finance reporting, customer-facing checkout and actual tender-specific refund postings. Implement gift card replacement/void, enforce recipient/bearer policy, redemption throttling and logging redaction.
5. Validate applicable accounting, tax and closed-loop store credit/gift-card rules before production.

## Tests (added, not executed)

Rule tests cover exact paise conservation, partial refunds, excess rejection, gift-code generation, explicit loyalty rates and default-off flags. Existing authorization tests remain. Run restore/build/test and isolated PostgreSQL concurrency/replay tests, followed by Razorpay sandbox tests and browser verification. Mixed tender remains blocked by the existing refund guard. No production deployment or balance mutation was performed.
