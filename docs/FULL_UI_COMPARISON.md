# Full source UI comparison

Original pre-real-auth architecture UI: `23926eb0d08a`. Compared to restored source `1b927ff9336167729a6102bc8c83a7412fc90e16`. This is a Git blob-level comparison of every original Razor page, layout, shared component and CSS file, not a rendered screenshot or pixel-diff test. Identical wrapper files may have changed dependencies; changed files include necessary API/auth/data work and cannot be treated as visual regressions by themselves.

- Original page count: 70; {"Changed file":69,"Identical file":1}.
- Original UI files reviewed by path/hash: 96; {"Identical file":15,"Changed file":75,"Replaced / removed":6}.
- No blanket rollback of authentication, payments, inventory, fulfillment or customer isolation.
- Auth: original two-column design and image restored; real credentials, password requirements, separate first/last name, reset token and role-based redirects retained. Original baseline uses common /login for staff and customer; no separate legacy admin login page.
- Admin: grouped navigation and original preview, dashboard metrics + recent orders, master table columns and search, catalog product images/price/quantity, dynamic editor fields, stock views, payment and fulfillment controls. 22 unconnected modules have original-style disabled shells; they are not operational.
- Storefront: hero, product cards, category/brand tiles, customer account pages, cart, checkout, order tracking, catalog filters, budget navigation, compare and support layouts. Header intentionally redesigned per request.
- Outstanding visual/functional parity: original homepage marketing/concern/reel/review sections, recently viewed, persistent comparison selection, original bulk-import and bulk-price drawers, automatic SKU generation controls, actual image file upload, live revenue chart, customer address editing, offers, rewards and unconnected admin APIs. No fake records, ratings, discounts or revenue charts restored.
- Category/brand/price/facet sorting is server-side for shop; wishlist category/brand/price filters remain local to actual saved products. Top-rated sorting omitted until reviews are connected.
- Manual browser viewport and authenticated screenshot comparison remain required; the repository connector does not render the app or use the user's local authenticated browser.

## All original pages

| Path | Original blob | Current blob | Source status |
|---|---|---|---|
| Pages/Admin/AbandonedCarts.razor | 6e7c750f | f76617f8 | Changed file |
| Pages/Admin/ActivityLogs.razor | 80cc9239 | bc8d4d53 | Changed file |
| Pages/Admin/AddProduct.razor | 472d1dbe | 0f0acbe2 | Changed file |
| Pages/Admin/AttributeValues.razor | 6fb8a584 | a27e4785 | Changed file |
| Pages/Admin/Attributes.razor | db14de3e | d1bf6887 | Changed file |
| Pages/Admin/BackofficeUsers.razor | 4432465a | 92bacb11 | Changed file |
| Pages/Admin/Banners.razor | 926670a8 | 379372cc | Changed file |
| Pages/Admin/Brands.razor | 5762aa17 | 6c9294fa | Changed file |
| Pages/Admin/Categories.razor | 16179ab7 | d349a647 | Changed file |
| Pages/Admin/CategoryAttributes.razor | 1f82bef4 | ceb1b428 | Changed file |
| Pages/Admin/Collections.razor | 7f05823b | 701fc595 | Changed file |
| Pages/Admin/Coupons.razor | 84a24e63 | 6338bd4a | Changed file |
| Pages/Admin/CustomerReports.razor | a0c94bcf | 617ba3a1 | Changed file |
| Pages/Admin/Customers.razor | 51ce231e | 04c75e26 | Changed file |
| Pages/Admin/Dashboard.razor | 697bd131 | c80a4861 | Changed file |
| Pages/Admin/EditProduct.razor | ba04aa12 | 0e48ad31 | Changed file |
| Pages/Admin/GiftCards.razor | 2d70dbe1 | 8414f3f1 | Changed file |
| Pages/Admin/HomepageBuilder.razor | 206e62cd | ce582a1a | Changed file |
| Pages/Admin/Inventory.razor | e63bf3b7 | 6118f87b | Changed file |
| Pages/Admin/InventoryReports.razor | ce3e37a0 | 772cd991 | Changed file |
| Pages/Admin/Invoices.razor | cf24782e | 8205f973 | Changed file |
| Pages/Admin/LowStock.razor | bffa2ca2 | 045c99a3 | Changed file |
| Pages/Admin/Loyalty.razor | ac859d14 | 1fcbcf89 | Changed file |
| Pages/Admin/MediaLibrary.razor | f93fcb23 | f8703411 | Changed file |
| Pages/Admin/NotificationSettings.razor | 38c4d992 | b488c943 | Changed file |
| Pages/Admin/Orders.razor | 21be4c7c | 1afb64aa | Changed file |
| Pages/Admin/PaymentSettings.razor | f5ba1581 | 88f0a821 | Changed file |
| Pages/Admin/Payments.razor | 5ec5a212 | 96edfb21 | Changed file |
| Pages/Admin/ProductBundles.razor | 417d076a | f0a68f88 | Changed file |
| Pages/Admin/ProductReports.razor | 2a84b560 | 42a845e0 | Changed file |
| Pages/Admin/Products.razor | d6a25c72 | 7b9d1896 | Changed file |
| Pages/Admin/Promotions.razor | a8cb28c8 | 94a4804f | Changed file |
| Pages/Admin/Reports.razor | 70393088 | 20211d49 | Changed file |
| Pages/Admin/Returns.razor | 08a01ca6 | 8ee179ac | Changed file |
| Pages/Admin/Reviews.razor | 1c00017b | 104bf999 | Changed file |
| Pages/Admin/SalesReports.razor | 5691dfef | 66ff5c60 | Changed file |
| Pages/Admin/SeoSettings.razor | 383ec743 | d7d2e39b | Changed file |
| Pages/Admin/Settings.razor | d7c2cf6a | a1aa8e17 | Changed file |
| Pages/Admin/Shipping.razor | 2f59a40f | da4d0c2b | Changed file |
| Pages/Admin/ShippingSettings.razor | cfe31017 | 912c6a98 | Changed file |
| Pages/Admin/StockTransactions.razor | cc47c04a | c1e3600d | Changed file |
| Pages/Admin/TaxSettings.razor | 3d21d62c | 490284c6 | Changed file |
| Pages/Customer/About.razor | 2121140b | ed66c78f | Changed file |
| Pages/Customer/Addresses.razor | 8df39835 | 41f24cf0 | Changed file |
| Pages/Customer/ApiStatus.razor | 0a10513d | 0a10513d | Identical file |
| Pages/Customer/Brands.razor | 948686ef | 6cba5238 | Changed file |
| Pages/Customer/Cart.razor | 85872661 | f1202e2e | Changed file |
| Pages/Customer/Category.razor | 77aa5eb1 | ea94a1f3 | Changed file |
| Pages/Customer/Checkout.razor | fe3d5978 | 7b6cd44c | Changed file |
| Pages/Customer/Compare.razor | c2d6a2d7 | f423cc12 | Changed file |
| Pages/Customer/ForgotPassword.razor | 51aff5c7 | 59773ccc | Changed file |
| Pages/Customer/Help.razor | ee04937f | 523205d5 | Changed file |
| Pages/Customer/Home.razor | 929d28ca | 0ddec40e | Changed file |
| Pages/Customer/Login.razor | 20da9c2e | 668e84ac | Changed file |
| Pages/Customer/Offers.razor | 1730b0bc | 7c90fdb1 | Changed file |
| Pages/Customer/OrderDetails.razor | fba6f735 | d0169ea2 | Changed file |
| Pages/Customer/OrderSuccess.razor | fdd21a04 | 7f7ff41f | Changed file |
| Pages/Customer/Orders.razor | a1c6ed2c | d452738f | Changed file |
| Pages/Customer/Privacy.razor | d4f85a3b | e86053d3 | Changed file |
| Pages/Customer/ProductDetails.razor | 491d9937 | 7bc11944 | Changed file |
| Pages/Customer/Products.razor | 5e66ea6f | 319de4bd | Changed file |
| Pages/Customer/Profile.razor | 8cd4e2c4 | 390d291a | Changed file |
| Pages/Customer/Register.razor | f2f85d05 | a4407b24 | Changed file |
| Pages/Customer/ResetPassword.razor | 1aa4b9b7 | e318f5e9 | Changed file |
| Pages/Customer/Returns.razor | 88a78b2f | 3db91689 | Changed file |
| Pages/Customer/Rewards.razor | ffa9f1af | 06e5d633 | Changed file |
| Pages/Customer/Search.razor | 4f31ff94 | c3e061f1 | Changed file |
| Pages/Customer/Terms.razor | 0280fd75 | 7c774982 | Changed file |
| Pages/Customer/TrackOrder.razor | b6bbae0c | b2755a06 | Changed file |
| Pages/Customer/Wishlist.razor | 988ebbe7 | 1b176d02 | Changed file |

## Layouts, shared components and CSS

| Path | Original blob | Current blob | Source status |
|---|---|---|---|
| Frontend/Elvorysa.Mobile/Components/MobileHome.razor | 1ea4d379 | 1ea4d379 | Identical file |
| Layout/AdminLayout.razor | 92cda7b2 | dc31ff33 | Changed file |
| Layout/CheckoutLayout.razor | 9f21d3c5 | 81a1eb42 | Changed file |
| Layout/CustomerLayout.razor | 80ea31f7 | 80ea31f7 | Identical file |
| Layout/EmptyLayout.razor | 4f3f76da | 4f3f76da | Identical file |
| Layout/MainLayout.razor | cdec1af5 | cdec1af5 | Identical file |
| Routes.razor | d3cc6b88 | 22ae5748 | Changed file |
| Shared/CatalogMasters.razor | a87b3304 | Removed | Replaced / removed |
| Shared/CatalogProductEditor.razor | 3ef9712d | Removed | Replaced / removed |
| Shared/CustomerOrderSummary.razor | b370e014 | Removed | Replaced / removed |
| Shared/Icon.razor | 89ae5173 | 89ae5173 | Identical file |
| Shared/PortalRecords.razor | 2f3eb650 | Removed | Replaced / removed |
| Shared/ProductCard.razor | 03f0464a | Removed | Replaced / removed |
| Shared/RecentlyViewed.razor | c43656c5 | Removed | Replaced / removed |
| Shared/StoreFooter.razor | 9e453d99 | 937d3f68 | Changed file |
| Shared/StoreHeader.razor | 3c8de013 | 243ef8ae | Changed file |
| Shared/UI/GlowBagAlert.razor | 349e5596 | 349e5596 | Identical file |
| Shared/UI/GlowHomePreview.razor | 79b55a31 | 79b55a31 | Identical file |
| Shared/UI/GlowSelect.razor | d8739f90 | d8739f90 | Identical file |
| _Imports.razor | 5a6bcbdc | 5a6bcbdc | Identical file |
| Components/App.razor | 1da43fb2 | 1da43fb2 | Identical file |
| Components/_Imports.razor | 949b36fa | 949b36fa | Identical file |
| wwwroot/css/app.css | 78aa787a | 78aa787a | Identical file |
| wwwroot/css/glow-ui.css | 999c1f38 | 999c1f38 | Identical file |
| wwwroot/css/pages.css | e1fe73f1 | b7476174 | Changed file |
| wwwroot/css/tailwind.css | 707b551d | 707b551d | Identical file |

## New UI files
- Pages/Admin/Refunds.razor
- Shared/CustomerAccountMenu.razor
- Shared/FulfillmentOrders.razor
- Shared/LiveCatalogMasters.razor
- Shared/LiveInventory.razor
- Shared/LiveProductCard.razor
- Shared/LiveProductEditor.razor
- Shared/LiveStoreCatalog.razor
- Shared/RealAuthForm.razor
- Shared/StoreConfigurationEditor.razor
- Shared/UnavailableFeature.razor
