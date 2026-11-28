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
- 25 customer/auth Razor pages and 40 admin Razor page files (dashboard has /admin and /admin/dashboard aliases).
- Vendor routes, navigation and seller payout screens removed.
- Shared admin layout and fixed demo role navigation; customer wrapper layout (existing page-owned headers retained to preserve behavior), minimal checkout layout, empty auth layout.
- GlowSelect generic single-select component integrated in category/brand filters and admin status/time-range filters. Multi-select and full EditContext validation remain pending.
- Additional admin modules use reusable editable mock-record tables. Dynamic attribute/value/mapping UI records exist, but are not yet linked to actual product editor or storefront filtering.
- Functional product add/edit, nested category relationships, variant generation, stock reservation/transaction linkage, CMS-to-homepage wiring, advanced customer pages, actual invoices/reports, rewards and integrations remain pending.
- Dashboard data, SVG product images and legal content are illustrative. Replace reference hero and artwork with licensed assets before launch.
- .NET compilation, browser and responsive behavior have not been verified. Run locally before merging or deploying.

See [finalized requirements](docs/REQUIREMENTS.md) for the full approved scope.
