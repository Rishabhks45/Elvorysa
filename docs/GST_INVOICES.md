# GST invoice issuance — restricted, opt-in implementation

This is not a certification of GST compliance. Review CGST Act sections 31 and 34, rules 46 and 53, and the business's applicable e-invoicing, HSN, place-of-supply, signature, tax and credit-note requirements with its accounting professional. References: https://cbic-gst.gov.in/gst-invoice-rules.html and https://taxinformation.cbic.gov.in/.

## Setup

1. Back up PostgreSQL. Apply migration `20261129000300_AddGstOrderSnapshots` after a successful restore/build and migration test.
2. Configure verified seller legal name, GSTIN, registered address, state, PIN and invoice prefix in Admin General settings. Configure the correct product HSN (this implementation requires eight digits) and tax rates before placing new orders.
3. Configure a QuestPDF license the business is entitled to use. See https://www.questpdf.com/license/guide.html. No license tier has been selected automatically.
4. Reconcile the existing invoice series (including invoices issued outside the application); make sure the selected prefix has no conflicts. Ensure production fonts can render all names/addresses.
5. Only after validating the legal/tax scope and testing, explicitly set `GstInvoices:Enabled=true` and `GstInvoices:PdfLicense` to the applicable license type.

Both issuance and live coupon features default to disabled.

### Automatic issuance (separate opt-in)

After the setup above, set `GstInvoices__AutoIssueFromUtc` on the API to the approved ISO 8601 UTC start time (for example, `2026-12-05T00:00:00Z`). Leave it unset to keep the manual flow. Use the intended go-live time, not a past date, unless the historical issuance scope has been explicitly reconciled. It is a payment cutoff, not a bill-date override.

The API scans for settled Live orders on or after that cutoff that are still eligible before dispatch. The worker uses the same validation, numbered sequence, PDF check and audit transaction as manual issuance; checking an already issued invoice cannot consume another number. Test payments are excluded. A candidate with incomplete snapshots is left for admin review. Confirm the invoice is available before dispatch, and use the existing manual issue action if the order needs review rather than bypassing a validation.

## Scope

- Single seller, domestic B2C, captured live Razorpay payment, no charged delivery, no mixed tender, strictly positive taxable goods, ordinary GST jurisdictions without UTGST for the seller. No IRN/QR, B2B billing, export/SEZ, cess, exempt goods, shipping tax allocation, or digital signing.
- Seller identity and HSN frozen at order placement; no historical backfill from the current catalog. Orders created before snapshot migration require manual review.
- Buyer address uses the saved shipping snapshot. Admin must verify place of supply and registration before issuing.
- Fiscal invoice series `PREFIX/YYZZ/NNNNN` uses India-local April–March year, at most 16 characters, per-series numbering and a transaction lock. The existing invoice number unique index remains in force. The existing order index is not unique, so all application issuers must use this service/lock. No public document storage.
- Admin can still issue manually before dispatch; downloads are available from Sales reports / GST invoices. Customer downloads from their own paid order detail. The PDF is rendered before committing issuance, and regenerated only from saved immutable data. Signature line is provided; digital signing is not implemented.
- Successful refund review uses the original invoice; a full-line refund can display exact original taxable and GST component amounts as a draft. Partial quantities and unmatched amounts are flagged for manual review. No numbered statutory credit note is issued, and no GST return filing is performed.

## Verification checklist — not executed

- Build and integration tests; migration forward/backward on isolated PostgreSQL.
- Fiscal-year boundary, concurrent issuance, retry same order, invalid historical HSN, changed catalog and seller profile, legacy invoice detection.
- GST component totals and rounding; intra/interstate place of supply; reject test payments, refunds before issue, mixed tender, shipping charges, unsupported jurisdictions and missing capture records.
- PDF render, pagination, text glyphs, no clipping, authenticated admin download and customer ownership isolation.
- Reconcile numbering and account for invoices from external systems. Confirm signing/e-invoicing obligations, shipping taxes, partial-return tax allocation and statutory credit-note policy before enabling production use.

Test orders deliberately do not consume statutory invoice numbers. Validate end-to-end issuance only in an isolated test database using controlled payment fixtures; never create fictitious live payment records in production.
