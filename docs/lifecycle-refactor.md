# Blazor Server lifecycle refactor — phase 1

Base: feature/elvorysa-loading-ux. No WASM, API contract, auth protocol or CSS changes.
- Public catalog service interface and implementation use the existing server-side public reader.
- Home, product detail and catalog hydrate successful public prerender data through PersistentComponentState.
- Catalog parameter equality avoids resets on unchanged route inputs; existing products remain visible during refresh.
- Product details cancel superseded slug loads and preserve selection on unchanged slug.
- UiSession coalesces in-flight reads and invalidates stale auth responses after sign in/out.

Manual regression checks (not yet executed): direct URL vs interactive navigation for /, /shop, /category, /search, /product; network logs for repeated API requests; same-route filters and variants; guest and authenticated header; session error and sign-out; prerender failure recovery; checkout and payment flow. Remaining: authenticated typed services, shared storefront layout migration, full page audit, shopping counts and notification feed. Preserve BFF security.
