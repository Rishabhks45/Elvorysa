# Email notifications — PostgreSQL transactional outbox

## Setup

1. Apply migration `20261129000400_AddEmailOutbox` after a successful build and isolated database migration test. The migration must be applied before deploying the new API, even if the sender is disabled, because business transactions persist outbox events.
2. Configure SMTP provider credentials using environment variables or a secret store. Never commit passwords. Existing SmtpReset configuration is independent and unchanged.
3. Set `EmailNotifications:Host`, `Port` (587 for STARTTLS), `Username`, `Password`, `From`, and `StoreOrigin` (trusted HTTPS storefront origin).
4. Set `EmailNotifications:DeliverEventsAfterUtc` to an explicit UTC activation cutoff (e.g. deployment time). Older events are skipped, not sent on activation. Events older than seven days also expire.
5. After isolated SMTP testing, enable `EmailNotifications:Enabled`. Recovery has its own opt-in flag `EmailNotifications:RecoveryEnabled`. Restart the API to apply configuration.

SMTP credentials never appear in the Admin delivery overview. Default flags are false. Use an isolated database and controlled verified recipient accounts for testing; do not send test messages to real customers.

## Events

| Code | Trigger | Extra variables |
|---|---|---|
| WELCOME | Customer registration | None |
| ORDER_CONFIRMED | Live-mode order placed | OrderNumber |
| PAYMENT_CONFIRMED | Verified live capture | OrderNumber, Amount |
| INVOICE_ISSUED | Invoice issued | OrderNumber, InvoiceNumber, PDF attachment |
| ORDER_SHIPPED | Shipment transition | OrderNumber, TrackingNumber |
| ORDER_DELIVERED | Delivery transition | OrderNumber |
| RETURN_UPDATED | Return request/status transition | OrderNumber, ReturnNumber, Status |
| REFUND_CONFIRMED | Verified live refund success | OrderNumber, Amount |
| CART_REMINDER | Eligible inactive active cart | None |

FirstName and Link are available to all events. Active matching Email templates override built-in defaults at send time. Inactive templates fall back to built-ins; they do not suppress an event. Unknown variables and unsupported event activation are rejected. Plain text only; password-reset tokens are never stored in this queue.

Every business event is added to the same database transaction as its source change. Unique event keys prevent duplicate enqueues on repeated transitions. SMTP processing happens after commit in a separate background scope. Shipment/return/payment/refund/invoice delivery checks live captured payment history; test payments are excluded. Order confirmation is enqueued only in live checkout mode. No historical bulk backfill.

Messages are sent to active verified customer accounts only. Unverified accounts wait six hours between checks and expire after seven days. Registration currently creates unverified email accounts; the existing password-reset path can establish email ownership. A dedicated email verification workflow remains a separate dependency.

## Delivery and recovery

Workers claim due rows using PostgreSQL FOR UPDATE SKIP LOCKED, release the lock before SMTP, and finalize using a lease ID. Explicit temporary SMTP rejection and preparation failure retry at 5, 10, 20 and 40 minutes, with at most five counted attempts. Permanent rejection is terminal. Ambiguous transport errors and expired sending leases are marked Unknown and are not automatically resent. Accepted means SMTP accepted the message, not actual inbox delivery. SMTP is not exactly-once. No bounce/complaint webhook or automatic manual-resend action is implemented.

Cart reminders require explicit saved customer consent and verified email. Scan every 15 minutes; eligible nonempty active carts are inactive at least 24 hours and no more than seven days, with no subsequent order. One event per cart and no more than one queued reminder per customer per seven days. Eligibility is rechecked at send time; opt-out is available even for an empty shopping bag. An in-flight SMTP send cannot be recalled.

Invoice attachments use ownership-checked saved invoice PDFs; the existing issuance and PDF configuration requirements still apply.

## Verification checklist — not executed

- Restore/build/test; migrate forward on isolated PostgreSQL.
- Verify rollback of business operation also rolls back email event; replay identical order/payment/refund transitions; race multiple workers.
- Use controlled SMTP test recipient; exercise acceptance, 4xx, 5xx, timeout, restart during lease, preparation failure, cutoff and expiry.
- Verify account ownership, email verification, disabled account, non-admin access, and secret/log redaction.
- Test cart consent, opt-out, changed/emptied cart, completed order, weekly suppression.
- Test invoice attachment size, owner, actual PDF rendering and email attachment display.
- Confirm SPF/DKIM/DMARC, provider sending limits, unsubscribe/consent obligations, bounce handling and log retention before production.
