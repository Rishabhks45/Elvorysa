# ELVORYSA web/backend production readiness

Mobile is explicitly excluded. This branch contains source changes; it does not deploy to production. Do not activate financial feature flags before isolated end-to-end tests and accounting review.

## New features and policy decisions

- Guest shopping bag uses tab-scoped session storage (variant identifiers, slugs and quantities only). Login merges server-validated quantities using max(existing, guest), not addition; invalid or over-capacity lines are reported and skipped. Checkout remains authenticated. No payment or price is trusted from browser storage.
- Public catalog, categories, brands, collections and offers use server public reads during prerendering. Authenticated account and checkout data remain client-session scoped. Sitemap includes public category/collection routes and published legal policies. Do not index private account/checkout pages.
- Loyalty earning is opt-in, only for newly delivered, gateway-only live orders. Points are based on post-discount merchandise subtotal before tax/shipping. The business must approve earning rate and expiry. Reversal uses the original award and cumulative successful merchandise refund proportion; unspent original-lot points are removed, spent/expired shortfalls are logged rather than creating debt. No retrospective earning.
- Loyalty redemption is opt-in, integer points, an explicit two-decimal rupee-per-point value, FIFO unexpired lots, per-unit allocations and original conversion/source snapshots. The online share retains at least one paise per unit and at least INR 1 overall. Restore original lots in reservation order; already expired points are recorded as refund plus expiry, not spendable.
- Full wallet/gift-card settlement is separately opt-in. It creates a StoreCredits payment and immutable ledger in the stock/order transaction, never a zero-rupee Razorpay request. Internal refunds restore the original sources without a gateway call. Finance sales distinguishes online capture from credits; cash-flow overview remains gateway-only. Internal-only refund column does not include the internal portion of mixed refunds.
- GST invoice/credit notes preserve original tax values and include loyalty payment split. Small rounding mismatches may be reconciled within four paise, subject to original tax component limits; material mismatches still require accounting review. Existing GST restrictions remain (domestic B2C, no charged delivery, no e-invoice/IRN). Tax treatment and the chosen rounding policy must be approved before statutory issuance.
- Failed Razorpay attempts are not final order cancellation. The current Orders API exposes created/attempted/paid states, and late capture can occur. Existing pre-initiation cancellation releases stock/rewards; started or uncertain payments must be reconciled, not forcibly released. See https://razorpay.com/docs/api/orders/ and payment late-authorization documentation.
- General settings accepts approved plain-text privacy, terms and return/refund policies. Public pages expose only approved content; legal text must be supplied by the business. Publishing does not itself implement an order-return deadline.

## Deployment and secrets

Use separate isolated staging/Test and production/Live databases. Configure backend `ConnectionStrings__DefaultConnection`, JWT signing material according to AUTHENTICATION.md, allowed HTTPS origins, and `TrustedBff__Secret` matched to frontend `Api__BffSecret` with a private backend `Api__BaseUrl`. Store credentials in the host secret store. Persist data protection/gateway encryption keys and uploaded media/avatar directories; do not commit secrets. Verify reverse proxy HTTPS, HSTS, BFF cookie settings, rate limits and session affinity/shared session design before scaling. Existing WebSessions are in-memory.

Run:
```
dotnet restore Elvorysa.Core.slnx
dotnet build Elvorysa.Core.slnx --no-restore
dotnet test Elvorysa.Core.slnx --no-build
dotnet publish Backend/Elvorysa.Api/Elvorysa.Api.csproj -c Release
dotnet publish Frontend/Elvorysa.WebServer/Elvorysa.WebServer.csproj -c Release
```
Apply migrations from a controlled deployment process after backup and a verified restore. Use API readiness `/api/v1/health/ready` to check DB connectivity. Readiness does not certify migrations or all dependencies.

Default financial activation flags remain off: RazorpayCheckout:Enabled, WalletRedemptionEnabled, GiftCardRedemptionEnabled, LoyaltyRedemptionEnabled, FullCreditCheckoutEnabled, RewardsEngine:AutomaticEarningEnabled, GstInvoices:Enabled, MixedTenderEnabled, CreditNotesEnabled, EmailNotifications:Enabled. Explicit earning and conversion settings and an appropriate QuestPDF license are required. See individual module docs for configuration.

## Backup/recovery

Use PostgreSQL's standard PGHOST, PGUSER, PGDATABASE, PGPASSFILE or protected credentials; do not put credentials in arguments or logs. Execute `bash scripts/backup-postgres.sh` with a protected BACKUP_DIR outside the repository; transfer encrypted backups to controlled offsite storage. The script checks archive listing and writes SHA-256. Restore only to an empty disposable database named *_restore_test using `bash scripts/restore-postgres-test.sh /path/to/archive.dump`. Back up uploaded media, gateway encryption/data protection keys and configuration separately. Set retention, RPO and RTO with the operator; test restores regularly. Do not run these scripts on production without operator authorization.

## Required launch verification

- GitHub CI on the final commit, real isolated PostgreSQL commerce lifecycle, migration consistency, concurrency/replay and role/ownership checks.
- Actual Razorpay Test-mode credentials and webhook: failed/late payment, successful capture, partial mixed refunds, duplicate callbacks, recovery. Do not mark sandbox verification from a fake provider.
- Controlled SMTP account: verified recipient, TLS acceptance, retry, attachment rendering, bounce handling and consent.
- Accounting review of GSTIN, HSN, rates, place of supply, signatures/IRN obligations, credit-note sequence and ledger/tax reconciliation.
- Browser matrix 360/390/768/1024/1440px: storefront, guest merge, auth, checkout, admin drawers/tables, keyboard/accessibility, PDF downloads. Check no overflow/blocked controls; measure Web Vitals and real API latency under load.
- Security audit: payment ownership, authorization, BFF allowlist, XSS/CSRF, abuse/rate limits, log secret redaction, dependency scanning, transport, session behavior, backup access, deployment permissions.
- Staging smoke via scripts/smoke-web.sh after configuration; verify actual business-approved policy copy and return processing policy. No actual deployment, credential use or production data changes are made by this branch.
