# GLOW Beauty Marketplace — UI-only prototype

Blazor Web App (.NET 10, Interactive Server) + Tailwind CSS 4 utility styles + component CSS. Preserves the original Tira-inspired home design. No database, backend APIs, real authentication, payment, messaging, shipping, or production integrations. All records and checkout interactions are mock data in a scoped in-memory UI state; refresh/reconnect may reset them. Vendor and admin mock records are independent of customer mock records. Dashboard metrics are illustrative, not calculated from customer orders. Do not enter real credentials or personal data.

## Run

Install the .NET 10 SDK. Extract the ZIP, open `GlowBeauty.csproj` in Visual Studio, or run:

```sh
cd GlowBeauty
dotnet restore
dotnet run
```

Open http://localhost:5080 (launch profile). The bundled stylesheet can be used without npm. For Tailwind edits: `npm install`, then `npm run css:watch` (or `npm run css:build`). New page layouts also use `wwwroot/css/pages.css`.

## Route guide

- `/` — homepage and hero carousel, category links and product discovery
- `/shop` — product listing, category/brand/price filters and sorting (`?category=Skin`, `?brand=GLOW%20LAB`, `?collection=new`)
- `/search?q=serum` — search results
- `/product/1` — product detail, quantity, wishlist and bag
- `/brands`, `/offers` — promotional collections
- `/wishlist`, `/cart`, `/checkout`, `/order-success/GL1002` — shopping flow (place a demo order first for corresponding order detail)
- `/login`, `/register`, `/forgot-password`, `/reset-password` — simulated account screens
- `/account`, `/account/orders`, `/account/orders/GL1001`, `/account/addresses` — profile, orders and addresses
- `/track-order`, `/returns`, `/help`, `/about`, `/privacy`, `/terms` — customer support and information
- `/vendor` — dashboard; `/vendor/products`, `/vendor/inventory`, `/vendor/orders`, `/vendor/returns`, `/vendor/earnings`, `/vendor/reviews`, `/vendor/settings` — vendor management
- `/admin` — dashboard; `/admin/customers`, `/admin/vendors`, `/admin/products`, `/admin/categories`, `/admin/brands`, `/admin/orders`, `/admin/returns`, `/admin/banners`, `/admin/coupons`, `/admin/promotions`, `/admin/reviews`, `/admin/earnings`, `/admin/reports`, `/admin/settings` — marketplace management

Vendor/admin tables have searching, status filters and local edit drawers. Add/remove actions are available where the mock module permits. Editors are generic field-based forms, not production workflows. All portal URLs are intentionally open without role security. Reports are illustrative; there is no export or live analytics. Beauty reels are illustrative static tiles. Product artwork is placeholder SVG; the initial hero photo comes from the supplied reference and must be replaced with owned/licensed imagery for production. Legal pages are placeholders, not final policies.

## Suggested local smoke test

1. Browse home, select a category, filter/sort and open a product.
2. Add item to bag, save wishlist, navigate across pages; change quantities and apply GLOW10.
3. Checkout with fictional details, place demo order, view order details and track using the displayed order ID.
4. Open login or register with fictional data, save profile and address.
5. Navigate vendor and admin pages, filter records, add/edit/delete a sample product or category.
6. Test desktop and mobile sizes.

## Verification status

The project was statically inspected and packaged. No .NET SDK is installed in the authoring environment, so build and runtime tests were not executed. Tailwind stylesheet inherited from the original project; new layout CSS is bundled. Validate locally before relying on the application.


## Dedicated Razor pages

The UI is organized under `Components/Pages/Customer` (25 pages), `Components/Pages/Vendor` (8 pages), and `Components/Pages/Admin` (15 pages). Shared UI state and page behavior are in `Components/PageLogic`. Existing routes are retained for the listed screens; `/category/{CategoryName}` is also available. The project is a UI prototype only, with in-memory demo data.
