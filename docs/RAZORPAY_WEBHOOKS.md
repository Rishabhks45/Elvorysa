# Razorpay webhook setup

## Dashboard configuration

Use the actual deployed public HTTPS API hostname. The following hostname is illustrative, not a confirmed deployment:
- Test: https://api.elvorysa.com/api/v1/webhooks/razorpay/test
- Live: https://api.elvorysa.com/api/v1/webhooks/razorpay/live

In each matching Razorpay dashboard mode, open Webhooks, add the corresponding endpoint, enter the same independent webhook secret as stored by the Admin configuration API, and select the following events:
- payment.authorized
- payment.captured
- payment.failed
- order.paid
- refund.created
- refund.processed
- refund.failed

Dashboard configuration is manual; this code does not register remote webhooks. Configure alert email in Razorpay dashboard. Use a public staging endpoint for test mode. Localhost alone is not reachable by Razorpay. Configure HTTPS termination and trusted forwarded scheme at ingress. See https://razorpay.com/docs/webhooks/validate-test/, https://razorpay.com/docs/webhooks/payments/, https://razorpay.com/docs/webhooks/refunds/.

## Storage and API

Third migration 20261129000200_AddRazorpayWebhookInbox adds payment_webhook_events and three columns to payment_gateway_configurations: previous_webhook_secret_encrypted, previous_webhook_secret_expires_at, webhook_account_id. Total 65 business tables plus EF history. Prior migrations unchanged.

POST /api/v1/webhooks/razorpay/test or /live is public only for provider delivery; authentication is the HMAC-SHA256 signature over exact raw body, checked in fixed time with the mode's decrypted webhook secret. Require a single X-Razorpay-Signature and x-razorpay-event-id header. Limit body to 256 KiB, reject content encoding. No JWT required. Invalid signature/account returns 401; missing configuration returns 503; malformed body/header returns 400; oversize 413; same event ID with conflicting body 409. Acknowledge 200 only after durable DB insert or confirmed duplicate. Database errors remain non-2xx. Optional configured merchant account ID is enforced. Test and Live should use different secrets; receiver does not infer mode from event data. Previous secret accepted for 48 hours after rotation; this grace period is an implementation choice, not Razorpay's guaranteed retry limit. No automatic secret expiry cleanup job; expired previous secret is ignored and cleared on next save.

The inbox stores provider, mode, event ID, event type, SHA-256 payload hash, account/order/payment/refund references, amount in minor units, currency, provider entity status/time, received time and processing status. No raw body, signature, card details, email, phone, or secret are retained. Unknown events stored as Ignored. Supported events stored as Pending; no financial state transitions. Unique indexes on (provider, mode, event_id) and (provider, mode, payload_hash) handle duplicate deliveries and replayed identical signed bodies. Configuration and inbox share the same transaction-level lock.

GET /api/v1/admin/payment-gateways/razorpay/webhook-events?mode=Test&status=Pending&page=1&pageSize=50 is AdminOnly. No secret or raw payload is returned. Status filters: Pending, Ignored, Processed, Failed. No manual replay/mark-processed action yet. The configuration response provides relative WebhookPath and RecommendedEvents.

## Required before enabling live payments

- Implement order/payment/refund creation and persist gateway mode, provider IDs, amounts/currency and safe credential rotation/version policy.
- Implement durable inbox reconciliation worker with retry/error metadata, fetch provider state by persisted IDs using server credentials, verify mode/account, local order linkage, amount/currency and captured state. Unknown/unmatched events must not mark orders paid. Do not rely on event order; authorized/failed events must not regress a captured payment, and order.paid/payment.captured must not duplicate fulfillment. Verify checkout signature independently. Refund confirmation must reconcile exact payment/refund IDs and cumulative amounts. Update business records, stock/order status and inbox outcome idempotently.
- Add operational alerts, retention policy for dedup history, recovery/replay workflow, provider API monitoring, checkout client and admin UI. Do not enable live checkout until these are verified. The inbox currently acknowledges receipt, not processing.
- Run build/tests, model-diff check and migration on disposable PostgreSQL DB. Test signed deliveries, invalid signatures, header conflicts, identical payload replay, Test/Live isolation, optional account matching, old/new secret retry, concurrent inserts, rollback, admin access and provider dashboard delivery. Added tests cover raw signature verification, parsing and rejection routes; not executed. No actual Razorpay dashboard or DB changes were made in this environment.
