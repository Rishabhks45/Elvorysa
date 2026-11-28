# GLOW Beauty — finalized scope

## Architecture
- Single-seller e-commerce, independent multiple brands, no vendor portal or seller payouts.
- .NET 10 Blazor Interactive Server and Tailwind CSS; no third-party UI component framework.
- Separate routed Razor pages and reusable shared UI components. Customer storefront preserves Tira-inspired design.
- Layouts: CustomerLayout, AdminLayout, CheckoutLayout and EmptyLayout. Admin sidebar 240px expanded / 72px collapsed, sticky top navigation, responsive mobile navigation.
- Fixed roles: Admin, BackofficeUser, Customer. Admin and backoffice share pages; Admin manages staff, financial reports, payments, settings and refund approvals. Customers self-register.
- UI-only first; backend, database, production auth and integrations later.

## Catalog
- Categories support nested ParentId hierarchy, including product type. Brands are independent.
- Dynamic attribute definitions, values and product-type mappings. Attribute input types: text, number, dropdown, multi-select, color, boolean, measurement, textarea. Mapping includes required, filterable, variant-axis and display order.
- Product specifications, SKU variant combinations, variant-wise price, images, barcode and quantity; minimum one SKU per product.
- Simple quantity inventory: total, reserved, available (calculated), low-stock threshold; stock movement history. No batch/FEFO tracking.
- Products, categories, brands, attributes, attribute values, mappings, collections, bundles, media library, bulk product/price updates.

## Admin modules
Dashboard; catalog; inventory and stock transactions; orders, returns/refunds, payments, shipping, GST invoices, abandoned carts; homepage builder, banners, coupons, promotions, reviews, loyalty, gift cards; customers and backoffice users; sales/product/inventory/customer reports; general, SEO, payment, shipping, tax and notification settings; activity logs.

## Customer modules
Home, category/product/brand listings, search, offers, collections, new arrivals, bestsellers, product details, dynamic filters/variants, wishlist, cart, comparison, checkout, confirmation, login/register/forgot/reset, account/profile/addresses/orders/order details, wallet, loyalty, gift cards, tracking, returns, help, contact, FAQs and legal pages.

## Custom UI
GlowSelect first, then reusable multi-select, input, textarea, checkbox, switch, button, data table, pagination, modal, drawer, toast, date picker, file upload, confirm dialog and loader. Single-select supports generic TItem/TValue, binding, search, clear, keyboard and outside close, disabled/read-only/loading and option templates. Full form validation and multi-select remain planned.

## Roadmap
1. Shared UI, layouts, demo roles and single-seller restructuring.
2. Functional catalog masters, product add/edit and variant generation.
3. Quantity-based inventory and order workflows.
4. Customer storefront, filters and checkout.
5. CMS and marketing: homepage section display order, visibility and item assignment.
6. Reports, rewards, wallet, gift cards and settings.
7. Build, responsive and interaction verification.
8. Backend and production integrations later.

Implementation status is recorded in README.md. A planned module is not necessarily a completed functional feature.
