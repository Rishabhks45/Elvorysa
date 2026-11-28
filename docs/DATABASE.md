# ELVORYSA database foundation

PostgreSQL database: `elvorysa_db`. EF Core 10, UUID client-generated PKs, snake_case, UTC timestamptz, INR numeric(18,2), measurement and rates numeric(18,4), JSONB for selected flexible or snapshot data. The original 63 business tables and the separate payment_gateway_configurations table are mapped (65 business tables total including payment_webhook_events). Four read-only reporting views are created by the initial migration; EF migration history is additional infrastructure. No vendor tables, batches or warehouses.

## Table inventory

| Module | Table | Entity | Foreign keys |
|---|---|---|---:|
| Identity | `users` | User | 0 |
| Identity | `user_addresses` | UserAddress | 1 |
| Identity | `refresh_tokens` | RefreshToken | 2 |
| Identity | `password_reset_tokens` | PasswordResetToken | 1 |
| Identity | `user_activity_logs` | UserActivityLog | 1 |
| Catalog | `categories` | Category | 3 |
| Catalog | `brands` | Brand | 2 |
| Catalog | `attributes` | AttributeDefinition | 2 |
| Catalog | `attribute_values` | AttributeValue | 1 |
| Catalog | `category_attributes` | CategoryAttribute | 2 |
| Catalog | `products` | Product | 4 |
| Catalog | `product_categories` | ProductCategory | 2 |
| Catalog | `product_attributes` | ProductAttribute | 3 |
| Catalog | `product_variants` | ProductVariant | 3 |
| Catalog | `product_variant_attributes` | ProductVariantAttribute | 3 |
| Catalog | `product_images` | ProductImage | 2 |
| Catalog | `inventory` | Inventory | 1 |
| Inventory | `inventory_transactions` | InventoryTransaction | 2 |
| Shopping | `carts` | Cart | 2 |
| Shopping | `cart_items` | CartItem | 2 |
| Shopping | `wishlists` | Wishlist | 2 |
| Shopping | `recently_viewed_products` | RecentlyViewedProduct | 2 |
| Shopping | `product_comparisons` | ProductComparison | 2 |
| Shopping | `product_reviews` | ProductReview | 3 |
| Shopping | `product_review_images` | ProductReviewImage | 1 |
| Orders | `orders` | Order | 1 |
| Orders | `order_items` | OrderItem | 2 |
| Orders | `order_addresses` | OrderAddress | 1 |
| Orders | `order_status_history` | OrderStatusHistory | 2 |
| Orders | `order_notes` | OrderNote | 2 |
| Fulfillment | `payments` | Payment | 1 |
| Fulfillment | `payment_transactions` | PaymentTransaction | 1 |
| Fulfillment | `shipments` | Shipment | 1 |
| Fulfillment | `shipment_items` | ShipmentItem | 2 |
| Fulfillment | `shipment_tracking_history` | ShipmentTrackingHistory | 1 |
| Fulfillment | `invoices` | Invoice | 1 |
| Returns | `return_requests` | ReturnRequest | 3 |
| Returns | `return_items` | ReturnItem | 2 |
| Returns | `return_images` | ReturnImage | 1 |
| Returns | `refunds` | Refund | 3 |
| Marketing | `coupons` | Coupon | 2 |
| Marketing | `coupon_products` | CouponProduct | 2 |
| Marketing | `coupon_categories` | CouponCategory | 2 |
| Marketing | `coupon_usages` | CouponUsage | 3 |
| Marketing | `collections` | Collection | 2 |
| Marketing | `collection_products` | CollectionProduct | 2 |
| Marketing | `product_bundles` | ProductBundle | 3 |
| Marketing | `product_bundle_items` | ProductBundleItem | 2 |
| Content | `homepage_sections` | HomepageSection | 2 |
| Content | `homepage_section_items` | HomepageSectionItem | 6 |
| Content | `banners` | Banner | 2 |
| Content | `media_files` | MediaFile | 1 |
| Rewards | `wallets` | Wallet | 1 |
| Rewards | `wallet_transactions` | WalletTransaction | 1 |
| Rewards | `loyalty_accounts` | LoyaltyAccount | 1 |
| Rewards | `loyalty_transactions` | LoyaltyTransaction | 1 |
| Rewards | `gift_cards` | GiftCard | 1 |
| Rewards | `gift_card_transactions` | GiftCardTransaction | 3 |
| Settings | `settings` | Setting | 1 |
| Settings | `tax_rates` | TaxRate | 2 |
| Settings | `shipping_methods` | ShippingMethod | 2 |
| Settings | `notification_templates` | NotificationTemplate | 2 |
| Settings | `notifications` | Notification | 1 |
| Settings | `payment_gateway_configurations` | PaymentGatewayConfiguration | 1 |
| Fulfillment | `payment_webhook_events` | PaymentWebhookEvent | 0 |

## Setup on a new empty development database

From repository root, after installing .NET 10 SDK and PostgreSQL, set the local credential via user secrets. Do not store passwords in Git. If the DB already has tables, do not apply this initial migration without inspecting them; no existing schema/data migration is provided.

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=elvorysa_db;Username=postgres;Password=YOUR_LOCAL_PASSWORD" --project Backend/Elvorysa.Api
dotnet tool install --global dotnet-ef --version 10.0.0
dotnet build Elvorysa.Core.slnx
dotnet ef migrations list --project Backend/Elvorysa.Persistence --startup-project Backend/Elvorysa.Api
dotnet ef migrations has-pending-model-changes --project Backend/Elvorysa.Persistence --startup-project Backend/Elvorysa.Api
dotnet ef migrations script --idempotent --project Backend/Elvorysa.Persistence --startup-project Backend/Elvorysa.Api -o elvorysa-migration.sql
# Review SQL and model-check results before applying to a new empty database.
dotnet ef database update --project Backend/Elvorysa.Persistence --startup-project Backend/Elvorysa.Api
```

## Implementation details

- Migration 20261128000100_InitialSchema contains explicit PostgreSQL DDL, FKs, indexes, checks, seed inserts and reporting views; Down drops views, relationships and tables. The frozen snapshot is separate from the runtime configuration. Migration DDL and snapshot are source-authored, not generated by the .NET CLI. Verify model-diff and SQL on a disposable database before deployment. Do not bypass pending-model validation.
- Seed rows: store brand/country/currency, disabled online payment and rewards flags, three inactive email templates. No default accounts/passwords, live payment credentials, real tax rates, demo products or invented shipping costs. Configure GST, shipping and notification delivery before launch.
- Category parent cannot reference itself; deeper cycles are prevented by future application commands. A product can have at most one primary category; at least one category and SKU, cross-category mappings, valid variant combinations and bundle cycle checks require transactional application validation. Composite FKs enforce selected attribute/value and image/variant ownership.
- User roles and product status are integer enums; other workflow statuses are bounded strings where checks are specified. Order status transitions and authorization are not implemented. Normalized email is unique; normalization must be done server-side.
- Inventory uses generated available_quantity; nonnegative/reservation checks and transaction delta checks exist. Reserve/dispatch/cancel/return operations must update quantity and ledger atomically with row-level concurrency control. Wallet, loyalty and gift card writes require transactional ledger updates. Idempotency keys are unique in reward ledgers. Ledger rows are modeled without soft-delete/update fields; database write permissions/append-only triggers are not installed. No actual payment processing, inventory command handlers or authorization in this phase.
- Order and line totals use a tax-exclusive subtotal convention; discounts are positive deductions, wallet/loyalty/gift-card credits are deductions. GST rounding, return/refund reconciliation, coupon limits, guest checkout, ownership across orders/shipments/returns and cumulative quantity/refund caps are application-service responsibilities. Do not infer financial settlement from report views. The report views show gross ordered/payable figures, not net revenue after returns, and sales date is IST.
- Soft-delete filters on selected entities; unique business keys are normally retained after deletion. Audit columns exist on major admin masters and selected events; population is a future application responsibility. Refresh/reset tokens and gift cards store hashes, not raw secrets.
- Existing UI remains demo-scoped; read-only API uses catalog DB context. Backend authentication and integration with all UI/mobile flows are separate phases.

## Validation checklist

1. Restore/build/test Core solution; inspect EF model and verify no unexpected model differences. Tests added but not executed in the authoring environment.
2. Create a disposable empty PostgreSQL database and override the connection string; apply migration, confirm 65 business tables and four views after all three migrations, inspect constraints, seed rows, run catalog GET endpoints (empty lists initially).
3. Validate invalid FK, duplicate email/SKU, negative stock, reserve > quantity, invalid review rating, duplicate idempotency keys, mismatched attribute value and variant image ownership against PostgreSQL.
4. Test rollback and re-apply ONLY on a disposable database. Down destroys schema and data; never run it on production without a reviewed recovery plan.

The second migration 20261129000100_AddPaymentGatewayConfigurations stores separate encrypted Razorpay Test/Live settings. See [Razorpay configuration](RAZORPAY_CONFIGURATION.md). Initial migration remains unchanged.

Third migration adds the signed webhook inbox and rotation metadata; see [webhooks](RAZORPAY_WEBHOOKS.md).
