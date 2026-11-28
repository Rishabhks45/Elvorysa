# GLOW Beauty — single-seller UI prototype

.NET 10 Blazor Interactive Server, Tailwind CSS and reusable custom UI. No database, backend API, production authentication, real payment/shipping or other integrations. Demo data is circuit-scoped and may reset on refresh or reconnect. Use fictional credentials and details only.

## Run
```sh
dotnet restore
dotnet run
```
Open http://localhost:5080. Bundled CSS is included; for Tailwind edits run npm install and npm run css:watch.

## Demo login
- Admin: admin@glowbeauty.com / Admin@123
- Backoffice: backoffice@glowbeauty.com / Backoffice@123
- Customer: fictional email and password (minimum 6 characters).
- Staff redirects to /admin/dashboard; customer redirects to /. Staff-only module restrictions are demo UI checks, not production authorization.

## Current implementation
- 27 customer/auth Razor pages and 42 admin Razor page files (dashboard has /admin and /admin/dashboard aliases).
- Vendor routes, navigation and seller payout screens removed.
- Shared admin layout and fixed demo role navigation; customer wrapper layout (existing page-owned headers retained to preserve behavior), minimal checkout layout, empty auth layout.
- GlowSelect generic single-select component integrated in category/brand filters and admin status/time-range filters. Multi-select and full EditContext validation remain pending.
- Catalog admin uses typed circuit-scoped in-memory CRUD for nested categories, brands, attributes, values and category mappings. Dedicated add/edit pages support mapped specifications, SKU combinations, prices, stock quantities and multiple local image uploads. CSV/XLSX import and percentage-based bulk selling-price updates are implemented.
- Customer storefront reads the active typed catalog in the same Blazor circuit; dynamic filters, SKU selection, bag, checkout, order snapshots, comparison, reviews, recently viewed and demo rewards are implemented. Separate browser tabs/circuits have independent catalog state; the homepage preview in a new tab does not share edits. Legacy inventory screens, stock reservations/transaction history, CMS wiring, actual invoices/reports and production integrations remain pending. Refresh/reconnect can reset data.
- Dashboard data, SVG product images and legal content are illustrative. Replace reference hero and artwork with licensed assets before launch.
- .NET compilation, browser and responsive behavior have not been verified. Run locally before merging or deploying.

See [finalized requirements](docs/REQUIREMENTS.md) for the full approved scope.

## Catalog import
Use the Products page CSV template, or the same columns in the first worksheet of an .xlsx file. Optional Specifications and VariantOptions columns use attribute-code=value; separate attributes with semicolons and multi-select specification options with pipes. Group repeated product name/category/brand rows into a single product with multiple SKUs. Existing SKUs are rejected. Imported products are drafts. Up to 500 rows and 200 variants per product; local image uploads up to 8 images, 2 MB each. No database or durable file storage.

## Customer demo rewards
Signed-in demo customers receive ₹100 wallet credit and 100 points. GLOWGIFT500 adds ₹500 once per email in the circuit. One point represents ₹1 demo credit; earn one point per ₹100 of final order total. Credits have no real value. Reviews are circuit-local and limited to one review per email/product. No verified-purchase enforcement or moderation yet.
