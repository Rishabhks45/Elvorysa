# Blazor Server lifecycle refactor — phase 1

Base: feature/elvorysa-loading-ux. No WASM, API contract, auth protocol or CSS changes.
- Public catalog service interface and implementation use the existing server-side public reader.
- Home, product detail and catalog hydrate successful public prerender data through PersistentComponentState.
- Catalog parameter equality avoids resets on unchanged route inputs; existing products remain visible during refresh.
- Product details cancel superseded slug loads and preserve selection on unchanged slug.
- UiSession coalesces in-flight reads and invalidates stale auth responses after sign in/out.

Manual regression checks (not yet executed): direct URL vs interactive navigation for /, /shop, /category, /search, /product; network logs for repeated API requests; same-route filters and variants; guest and authenticated header; session error and sign-out; prerender failure recovery; checkout and payment flow. Remaining: authenticated typed services, shared storefront layout migration, full page audit, shopping counts and notification feed. Preserve BFF security.

## Phase 2
- Shared storefront layout is used by customer storefront pages, catalog and policy routes. Checkout/auth/admin layouts remain separate.
- Shopping service/state supplies live bag (total quantity) and wishlist (unique product) counts; guest session storage, merge and checkout mutations trigger refresh. Avatar mutation explicitly refreshes persistent header.
- Staff-only notification query reads committed order history, return requests, successful payments, failed payment attempts and completed refunds. The latest 50 entries are refreshed every 15 seconds. Read markers are browser-local per staff ID; not synchronized across devices. Low-stock count is a current summary, not a historical event. Clicking a notification filters the orders screen by the order ID.
- PostgreSQL regression assertions and anonymous/customer authorization coverage added. Run commerce CI and manual browser checks before deployment.
