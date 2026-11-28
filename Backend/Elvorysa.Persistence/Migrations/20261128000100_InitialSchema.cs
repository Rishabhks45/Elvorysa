using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Elvorysa.Persistence.Migrations;

[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261128000100_InitialSchema")]
public sealed class InitialSchema : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
CREATE TABLE "users" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "first_name" character varying(100) NOT NULL,
    "last_name" character varying(100) NOT NULL,
    "email" character varying(254) NOT NULL,
    "normalized_email" character varying(254) NOT NULL,
    "mobile" character varying(20),
    "password_hash" character varying(512) NOT NULL,
    "role" integer DEFAULT 3 NOT NULL,
    "is_active" boolean DEFAULT true NOT NULL,
    "email_verified" boolean DEFAULT false NOT NULL,
    "mobile_verified" boolean DEFAULT false NOT NULL,
    "last_login_at" timestamp with time zone,
    "lockout_end" timestamp with time zone,
    "access_failed_count" integer DEFAULT 0 NOT NULL,
    "two_factor_enabled" boolean DEFAULT false NOT NULL,
    CONSTRAINT "pk_users" PRIMARY KEY ("id"),
    CONSTRAINT "ck_users_1" CHECK (role IN (1,2,3)),
    CONSTRAINT "ck_users_2" CHECK (access_failed_count >= 0)
);

CREATE TABLE "user_addresses" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "user_id" uuid NOT NULL,
    "type" character varying(20) NOT NULL,
    "full_name" character varying(160) NOT NULL,
    "mobile" character varying(20) NOT NULL,
    "address_line1" character varying(250) NOT NULL,
    "address_line2" character varying(250),
    "city" character varying(100) NOT NULL,
    "state" character varying(100) NOT NULL,
    "country" character varying(2) DEFAULT 'IN' NOT NULL,
    "postal_code" character varying(20) NOT NULL,
    "is_default" boolean DEFAULT false NOT NULL,
    CONSTRAINT "pk_user_addresses" PRIMARY KEY ("id"),
    CONSTRAINT "ck_user_addresses_1" CHECK (type IN ('Shipping','Billing','Other'))
);

CREATE TABLE "refresh_tokens" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "user_id" uuid NOT NULL,
    "token_hash" character varying(128) NOT NULL,
    "expires_at" timestamp with time zone NOT NULL,
    "revoked_at" timestamp with time zone,
    "replaced_by_token_id" uuid,
    "created_ip" character varying(64),
    "revoked_ip" character varying(64),
    CONSTRAINT "pk_refresh_tokens" PRIMARY KEY ("id")
);

CREATE TABLE "password_reset_tokens" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "user_id" uuid NOT NULL,
    "token_hash" character varying(128) NOT NULL,
    "expires_at" timestamp with time zone NOT NULL,
    "used_at" timestamp with time zone,
    CONSTRAINT "pk_password_reset_tokens" PRIMARY KEY ("id")
);

CREATE TABLE "user_activity_logs" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "user_id" uuid,
    "action" character varying(100) NOT NULL,
    "entity_name" character varying(100) NOT NULL,
    "entity_id" uuid,
    "old_values" jsonb,
    "new_values" jsonb,
    "ip_address" character varying(64),
    CONSTRAINT "pk_user_activity_logs" PRIMARY KEY ("id")
);

CREATE TABLE "categories" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "parent_id" uuid,
    "name" character varying(160) NOT NULL,
    "slug" character varying(180) NOT NULL,
    "description" text,
    "image_url" text,
    "display_order" integer DEFAULT 0 NOT NULL,
    "is_active" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_categories" PRIMARY KEY ("id"),
    CONSTRAINT "ck_categories_1" CHECK (parent_id IS NULL OR parent_id <> id)
);

CREATE TABLE "brands" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "name" character varying(160) NOT NULL,
    "slug" character varying(180) NOT NULL,
    "description" text,
    "logo_url" text,
    "is_featured" boolean DEFAULT false NOT NULL,
    "is_active" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_brands" PRIMARY KEY ("id")
);

CREATE TABLE "attributes" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "name" character varying(160) NOT NULL,
    "code" character varying(100) NOT NULL,
    "input_type" character varying(20) NOT NULL,
    "unit" character varying(40),
    "is_active" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_attributes" PRIMARY KEY ("id"),
    CONSTRAINT "ck_attributes_1" CHECK (input_type IN ('Text','Textarea','Number','Dropdown','MultiSelect','Color','Boolean','Measurement'))
);

CREATE TABLE "attribute_values" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "attribute_id" uuid NOT NULL,
    "value" character varying(200) NOT NULL,
    "color_code" character varying(16),
    "display_order" integer DEFAULT 0 NOT NULL,
    "is_active" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_attribute_values" PRIMARY KEY ("id"),
    CONSTRAINT "ak_attribute_values_id_attribute_id" UNIQUE ("id", "attribute_id")
);

CREATE TABLE "category_attributes" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "category_id" uuid NOT NULL,
    "attribute_id" uuid NOT NULL,
    "is_required" boolean DEFAULT false NOT NULL,
    "is_filterable" boolean DEFAULT false NOT NULL,
    "is_variant_axis" boolean DEFAULT false NOT NULL,
    "display_order" integer DEFAULT 0 NOT NULL,
    CONSTRAINT "pk_category_attributes" PRIMARY KEY ("id")
);

CREATE TABLE "products" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "brand_id" uuid NOT NULL,
    "name" character varying(200) NOT NULL,
    "slug" character varying(220) NOT NULL,
    "description" text NOT NULL,
    "ingredients" text,
    "benefits" text,
    "how_to_use" text,
    "warnings" text,
    "status" integer DEFAULT 1 NOT NULL,
    "hsn_code" character varying(20),
    "tax_rate_id" uuid,
    "meta_title" character varying(200),
    "meta_description" character varying(500),
    CONSTRAINT "pk_products" PRIMARY KEY ("id"),
    CONSTRAINT "ck_products_1" CHECK (status IN (1,2,3))
);

CREATE TABLE "product_categories" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "product_id" uuid NOT NULL,
    "category_id" uuid NOT NULL,
    "is_primary" boolean DEFAULT false NOT NULL,
    CONSTRAINT "pk_product_categories" PRIMARY KEY ("id")
);

CREATE TABLE "product_attributes" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "product_id" uuid NOT NULL,
    "attribute_id" uuid NOT NULL,
    "attribute_value_id" uuid,
    "text_value" text,
    "number_value" numeric(18,4),
    "boolean_value" boolean,
    CONSTRAINT "pk_product_attributes" PRIMARY KEY ("id"),
    CONSTRAINT "ck_product_attributes_1" CHECK (num_nonnulls(attribute_value_id,text_value,number_value,boolean_value) = 1)
);

CREATE TABLE "product_variants" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "product_id" uuid NOT NULL,
    "sku" character varying(100) NOT NULL,
    "barcode" character varying(100),
    "combination_key" character varying(500) NOT NULL,
    "mrp" numeric(18,2) NOT NULL,
    "selling_price" numeric(18,2) NOT NULL,
    "cost_price" numeric(18,2) NOT NULL,
    "weight_grams" numeric(18,4),
    "length_cm" numeric(18,4),
    "width_cm" numeric(18,4),
    "height_cm" numeric(18,4),
    "is_active" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_product_variants" PRIMARY KEY ("id"),
    CONSTRAINT "ak_product_variants_id_product_id" UNIQUE ("id", "product_id"),
    CONSTRAINT "ck_product_variants_1" CHECK (mrp > 0 AND selling_price >= 0 AND selling_price <= mrp AND cost_price >= 0),
    CONSTRAINT "ck_product_variants_2" CHECK ((weight_grams IS NULL OR weight_grams >= 0) AND (length_cm IS NULL OR length_cm >= 0) AND (width_cm IS NULL OR width_cm >= 0) AND (height_cm IS NULL OR height_cm >= 0))
);

CREATE TABLE "product_variant_attributes" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "product_variant_id" uuid NOT NULL,
    "attribute_id" uuid NOT NULL,
    "attribute_value_id" uuid NOT NULL,
    CONSTRAINT "pk_product_variant_attributes" PRIMARY KEY ("id")
);

CREATE TABLE "product_images" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "product_id" uuid NOT NULL,
    "product_variant_id" uuid,
    "image_url" text NOT NULL,
    "alt_text" character varying(250),
    "is_primary" boolean DEFAULT false NOT NULL,
    "display_order" integer DEFAULT 0 NOT NULL,
    CONSTRAINT "pk_product_images" PRIMARY KEY ("id")
);

CREATE TABLE "inventory" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "product_variant_id" uuid NOT NULL,
    "quantity" integer DEFAULT 0 NOT NULL,
    "reserved_quantity" integer DEFAULT 0 NOT NULL,
    "available_quantity" integer GENERATED ALWAYS AS (quantity - reserved_quantity) STORED NOT NULL,
    "low_stock_threshold" integer DEFAULT 5 NOT NULL,
    CONSTRAINT "pk_inventory" PRIMARY KEY ("id"),
    CONSTRAINT "ck_inventory_1" CHECK (quantity >= 0 AND reserved_quantity >= 0 AND reserved_quantity <= quantity AND low_stock_threshold >= 0)
);

CREATE TABLE "inventory_transactions" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "product_variant_id" uuid NOT NULL,
    "type" character varying(25) NOT NULL,
    "quantity_change" integer NOT NULL,
    "reserved_quantity_change" integer NOT NULL,
    "previous_quantity" integer NOT NULL,
    "new_quantity" integer NOT NULL,
    "previous_reserved_quantity" integer NOT NULL,
    "new_reserved_quantity" integer NOT NULL,
    "reference_type" character varying(50),
    "reference_id" uuid,
    "remarks" text,
    "created_by" uuid,
    CONSTRAINT "pk_inventory_transactions" PRIMARY KEY ("id"),
    CONSTRAINT "ck_inventory_transactions_1" CHECK (type IN ('Opening','Reserve','Release','Dispatch','Return','Damage','Adjustment')),
    CONSTRAINT "ck_inventory_transactions_2" CHECK (previous_quantity >= 0 AND new_quantity >= 0 AND previous_reserved_quantity BETWEEN 0 AND previous_quantity AND new_reserved_quantity BETWEEN 0 AND new_quantity),
    CONSTRAINT "ck_inventory_transactions_3" CHECK (new_quantity = previous_quantity + quantity_change AND new_reserved_quantity = previous_reserved_quantity + reserved_quantity_change),
    CONSTRAINT "ck_inventory_transactions_4" CHECK (quantity_change <> 0 OR reserved_quantity_change <> 0)
);

CREATE TABLE "carts" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "user_id" uuid,
    "session_id" character varying(128),
    "status" character varying(20) DEFAULT 'Active' NOT NULL,
    "coupon_id" uuid,
    "expires_at" timestamp with time zone,
    CONSTRAINT "pk_carts" PRIMARY KEY ("id"),
    CONSTRAINT "ck_carts_1" CHECK (user_id IS NOT NULL OR session_id IS NOT NULL),
    CONSTRAINT "ck_carts_2" CHECK (status IN ('Active','Converted','Abandoned','Expired'))
);

CREATE TABLE "cart_items" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "cart_id" uuid NOT NULL,
    "product_variant_id" uuid NOT NULL,
    "quantity" integer NOT NULL,
    CONSTRAINT "pk_cart_items" PRIMARY KEY ("id"),
    CONSTRAINT "ck_cart_items_1" CHECK (quantity > 0)
);

CREATE TABLE "wishlists" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "user_id" uuid NOT NULL,
    "product_id" uuid NOT NULL,
    CONSTRAINT "pk_wishlists" PRIMARY KEY ("id")
);

CREATE TABLE "recently_viewed_products" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "user_id" uuid NOT NULL,
    "product_id" uuid NOT NULL,
    "viewed_at" timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT "pk_recently_viewed_products" PRIMARY KEY ("id")
);

CREATE TABLE "product_comparisons" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "user_id" uuid NOT NULL,
    "product_id" uuid NOT NULL,
    CONSTRAINT "pk_product_comparisons" PRIMARY KEY ("id")
);

CREATE TABLE "product_reviews" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "user_id" uuid NOT NULL,
    "product_id" uuid NOT NULL,
    "order_item_id" uuid,
    "rating" integer NOT NULL,
    "title" character varying(200),
    "comment" text,
    "status" character varying(20) DEFAULT 'Pending' NOT NULL,
    CONSTRAINT "pk_product_reviews" PRIMARY KEY ("id"),
    CONSTRAINT "ck_product_reviews_1" CHECK (rating BETWEEN 1 AND 5),
    CONSTRAINT "ck_product_reviews_2" CHECK (status IN ('Pending','Approved','Rejected'))
);

CREATE TABLE "product_review_images" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "product_review_id" uuid NOT NULL,
    "image_url" text NOT NULL,
    CONSTRAINT "pk_product_review_images" PRIMARY KEY ("id")
);

CREATE TABLE "orders" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "order_number" character varying(50) NOT NULL,
    "user_id" uuid,
    "order_status" character varying(30) DEFAULT 'Pending' NOT NULL,
    "payment_status" character varying(25) DEFAULT 'Pending' NOT NULL,
    "subtotal" numeric(18,2) NOT NULL,
    "discount" numeric(18,2) DEFAULT 0 NOT NULL,
    "tax" numeric(18,2) DEFAULT 0 NOT NULL,
    "shipping" numeric(18,2) DEFAULT 0 NOT NULL,
    "wallet" numeric(18,2) DEFAULT 0 NOT NULL,
    "loyalty" numeric(18,2) DEFAULT 0 NOT NULL,
    "gift_card_amount" numeric(18,2) DEFAULT 0 NOT NULL,
    "grand_total" numeric(18,2) NOT NULL,
    "coupon_code" character varying(100),
    "placed_at" timestamp with time zone DEFAULT now() NOT NULL,
    "currency" character varying(3) DEFAULT 'INR' NOT NULL,
    CONSTRAINT "pk_orders" PRIMARY KEY ("id"),
    CONSTRAINT "ck_orders_1" CHECK (order_status IN ('Pending','Confirmed','Processing','Packed','Shipped','OutForDelivery','Delivered','Cancelled','PartiallyReturned','Returned')),
    CONSTRAINT "ck_orders_2" CHECK (payment_status IN ('Pending','Authorized','Paid','Failed','PartiallyRefunded','Refunded')),
    CONSTRAINT "ck_orders_3" CHECK (subtotal >= 0 AND discount >= 0 AND tax >= 0 AND shipping >= 0 AND wallet >= 0 AND loyalty >= 0 AND gift_card_amount >= 0 AND grand_total >= 0),
    CONSTRAINT "ck_orders_4" CHECK (grand_total = subtotal - discount + tax + shipping - wallet - loyalty - gift_card_amount),
    CONSTRAINT "ck_orders_5" CHECK (currency = 'INR')
);

CREATE TABLE "order_items" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "order_id" uuid NOT NULL,
    "product_variant_id" uuid NOT NULL,
    "product_name" character varying(200) NOT NULL,
    "brand_name" character varying(160) NOT NULL,
    "variant_name" character varying(250),
    "sku" character varying(100) NOT NULL,
    "quantity" integer NOT NULL,
    "unit_price" numeric(18,2) NOT NULL,
    "discount" numeric(18,2) DEFAULT 0 NOT NULL,
    "tax_rate" numeric(18,4) DEFAULT 0 NOT NULL,
    "tax_amount" numeric(18,2) DEFAULT 0 NOT NULL,
    "total" numeric(18,2) NOT NULL,
    CONSTRAINT "pk_order_items" PRIMARY KEY ("id"),
    CONSTRAINT "ck_order_items_1" CHECK (quantity > 0 AND unit_price >= 0 AND discount >= 0 AND tax_rate BETWEEN 0 AND 100 AND tax_amount >= 0 AND total >= 0),
    CONSTRAINT "ck_order_items_2" CHECK (total = quantity * unit_price - discount + tax_amount)
);

CREATE TABLE "order_addresses" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "order_id" uuid NOT NULL,
    "type" character varying(20) NOT NULL,
    "full_name" character varying(160) NOT NULL,
    "mobile" character varying(20) NOT NULL,
    "address_line1" character varying(250) NOT NULL,
    "address_line2" character varying(250),
    "city" character varying(100) NOT NULL,
    "state" character varying(100) NOT NULL,
    "country" character varying(2) DEFAULT 'IN' NOT NULL,
    "postal_code" character varying(20) NOT NULL,
    CONSTRAINT "pk_order_addresses" PRIMARY KEY ("id"),
    CONSTRAINT "ck_order_addresses_1" CHECK (type IN ('Shipping','Billing'))
);

CREATE TABLE "order_status_history" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "order_id" uuid NOT NULL,
    "previous_status" character varying(30),
    "new_status" character varying(30) NOT NULL,
    "remarks" text,
    "changed_by" uuid,
    CONSTRAINT "pk_order_status_history" PRIMARY KEY ("id")
);

CREATE TABLE "order_notes" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "order_id" uuid NOT NULL,
    "user_id" uuid,
    "note" text NOT NULL,
    "is_internal" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_order_notes" PRIMARY KEY ("id")
);

CREATE TABLE "payments" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "order_id" uuid NOT NULL,
    "method" character varying(30) NOT NULL,
    "gateway" character varying(60),
    "amount" numeric(18,2) NOT NULL,
    "status" character varying(25) DEFAULT 'Pending' NOT NULL,
    "transaction_id" character varying(200),
    "gateway_order_id" character varying(200),
    "paid_at" timestamp with time zone,
    "currency" character varying(3) DEFAULT 'INR' NOT NULL,
    CONSTRAINT "pk_payments" PRIMARY KEY ("id"),
    CONSTRAINT "ck_payments_1" CHECK (amount > 0),
    CONSTRAINT "ck_payments_2" CHECK (currency = 'INR'),
    CONSTRAINT "ck_payments_3" CHECK (status IN ('Pending','Authorized','Paid','Failed','Cancelled','PartiallyRefunded','Refunded'))
);

CREATE TABLE "payment_transactions" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "payment_id" uuid NOT NULL,
    "type" character varying(30) NOT NULL,
    "gateway_reference" character varying(200),
    "amount" numeric(18,2) NOT NULL,
    "status" character varying(30) NOT NULL,
    "response_json" jsonb,
    CONSTRAINT "pk_payment_transactions" PRIMARY KEY ("id"),
    CONSTRAINT "ck_payment_transactions_1" CHECK (amount >= 0)
);

CREATE TABLE "shipments" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "order_id" uuid NOT NULL,
    "courier" character varying(100),
    "tracking_number" character varying(120),
    "awb" character varying(120),
    "status" character varying(30) DEFAULT 'Pending' NOT NULL,
    "shipped_at" timestamp with time zone,
    "delivered_at" timestamp with time zone,
    CONSTRAINT "pk_shipments" PRIMARY KEY ("id"),
    CONSTRAINT "ck_shipments_1" CHECK (status IN ('Pending','Packed','Shipped','InTransit','OutForDelivery','Delivered','Failed','Returned','Cancelled'))
);

CREATE TABLE "shipment_items" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "shipment_id" uuid NOT NULL,
    "order_item_id" uuid NOT NULL,
    "quantity" integer NOT NULL,
    CONSTRAINT "pk_shipment_items" PRIMARY KEY ("id"),
    CONSTRAINT "ck_shipment_items_1" CHECK (quantity > 0)
);

CREATE TABLE "shipment_tracking_history" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "shipment_id" uuid NOT NULL,
    "status" character varying(50) NOT NULL,
    "location" character varying(200),
    "description" text,
    "event_at" timestamp with time zone NOT NULL,
    CONSTRAINT "pk_shipment_tracking_history" PRIMARY KEY ("id")
);

CREATE TABLE "invoices" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "order_id" uuid NOT NULL,
    "invoice_number" character varying(80) NOT NULL,
    "invoice_date" timestamp with time zone NOT NULL,
    "seller_snapshot" jsonb NOT NULL,
    "buyer_snapshot" jsonb NOT NULL,
    "tax_breakdown_json" jsonb NOT NULL,
    "total" numeric(18,2) NOT NULL,
    "pdf_url" text,
    CONSTRAINT "pk_invoices" PRIMARY KEY ("id"),
    CONSTRAINT "ck_invoices_1" CHECK (total >= 0)
);

CREATE TABLE "return_requests" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "return_number" character varying(50) NOT NULL,
    "order_id" uuid NOT NULL,
    "user_id" uuid,
    "reason" character varying(200) NOT NULL,
    "description" text,
    "status" character varying(25) DEFAULT 'Requested' NOT NULL,
    "requested_at" timestamp with time zone DEFAULT now() NOT NULL,
    "approved_by" uuid,
    "approved_at" timestamp with time zone,
    CONSTRAINT "pk_return_requests" PRIMARY KEY ("id"),
    CONSTRAINT "ck_return_requests_1" CHECK (status IN ('Requested','Approved','Rejected','PickupScheduled','Received','Inspected','Completed','Cancelled'))
);

CREATE TABLE "return_items" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "return_request_id" uuid NOT NULL,
    "order_item_id" uuid NOT NULL,
    "quantity" integer NOT NULL,
    "condition" character varying(30),
    "refund_amount" numeric(18,2) DEFAULT 0 NOT NULL,
    "restock" boolean DEFAULT false NOT NULL,
    "status" character varying(25) DEFAULT 'Pending' NOT NULL,
    CONSTRAINT "pk_return_items" PRIMARY KEY ("id"),
    CONSTRAINT "ck_return_items_1" CHECK (quantity > 0 AND refund_amount >= 0),
    CONSTRAINT "ck_return_items_2" CHECK (status IN ('Pending','Approved','Rejected','Received','Inspected','Completed'))
);

CREATE TABLE "return_images" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "return_request_id" uuid NOT NULL,
    "image_url" text NOT NULL,
    CONSTRAINT "pk_return_images" PRIMARY KEY ("id")
);

CREATE TABLE "refunds" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "return_request_id" uuid NOT NULL,
    "payment_id" uuid,
    "method" character varying(30) NOT NULL,
    "amount" numeric(18,2) NOT NULL,
    "gateway_refund_id" character varying(200),
    "status" character varying(25) DEFAULT 'Pending' NOT NULL,
    "approved_by" uuid,
    "refunded_at" timestamp with time zone,
    CONSTRAINT "pk_refunds" PRIMARY KEY ("id"),
    CONSTRAINT "ck_refunds_1" CHECK (amount > 0),
    CONSTRAINT "ck_refunds_2" CHECK (status IN ('Pending','Approved','Processing','Succeeded','Failed','Rejected'))
);

CREATE TABLE "coupons" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "code" character varying(100) NOT NULL,
    "discount_type" character varying(20) NOT NULL,
    "discount_value" numeric(18,2) NOT NULL,
    "min_order" numeric(18,2) DEFAULT 0 NOT NULL,
    "max_discount" numeric(18,2),
    "usage_limit" integer,
    "per_user_limit" integer,
    "starts_at" timestamp with time zone,
    "expires_at" timestamp with time zone,
    "is_active" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_coupons" PRIMARY KEY ("id"),
    CONSTRAINT "ck_coupons_1" CHECK (discount_type IN ('Fixed','Percentage')),
    CONSTRAINT "ck_coupons_2" CHECK (discount_value > 0 AND min_order >= 0 AND (max_discount IS NULL OR max_discount >= 0) AND (discount_type <> 'Percentage' OR discount_value <= 100)),
    CONSTRAINT "ck_coupons_3" CHECK ((usage_limit IS NULL OR usage_limit > 0) AND (per_user_limit IS NULL OR per_user_limit > 0)),
    CONSTRAINT "ck_coupons_4" CHECK (starts_at IS NULL OR expires_at IS NULL OR expires_at > starts_at)
);

CREATE TABLE "coupon_products" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "coupon_id" uuid NOT NULL,
    "product_id" uuid NOT NULL,
    CONSTRAINT "pk_coupon_products" PRIMARY KEY ("id")
);

CREATE TABLE "coupon_categories" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "coupon_id" uuid NOT NULL,
    "category_id" uuid NOT NULL,
    CONSTRAINT "pk_coupon_categories" PRIMARY KEY ("id")
);

CREATE TABLE "coupon_usages" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "coupon_id" uuid NOT NULL,
    "user_id" uuid,
    "order_id" uuid NOT NULL,
    "discount" numeric(18,2) NOT NULL,
    "used_at" timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT "pk_coupon_usages" PRIMARY KEY ("id"),
    CONSTRAINT "ck_coupon_usages_1" CHECK (discount >= 0)
);

CREATE TABLE "collections" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "name" character varying(160) NOT NULL,
    "slug" character varying(180) NOT NULL,
    "description" text,
    "image_url" text,
    "display_order" integer DEFAULT 0 NOT NULL,
    "is_active" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_collections" PRIMARY KEY ("id")
);

CREATE TABLE "collection_products" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "collection_id" uuid NOT NULL,
    "product_id" uuid NOT NULL,
    "display_order" integer DEFAULT 0 NOT NULL,
    CONSTRAINT "pk_collection_products" PRIMARY KEY ("id")
);

CREATE TABLE "product_bundles" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "product_id" uuid NOT NULL,
    "bundle_name" character varying(200) NOT NULL,
    "is_active" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_product_bundles" PRIMARY KEY ("id")
);

CREATE TABLE "product_bundle_items" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "product_bundle_id" uuid NOT NULL,
    "product_variant_id" uuid NOT NULL,
    "quantity" integer NOT NULL,
    CONSTRAINT "pk_product_bundle_items" PRIMARY KEY ("id"),
    CONSTRAINT "ck_product_bundle_items_1" CHECK (quantity > 0)
);

CREATE TABLE "homepage_sections" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "type" character varying(50) NOT NULL,
    "title" character varying(200) NOT NULL,
    "subtitle" character varying(500),
    "display_order" integer DEFAULT 0 NOT NULL,
    "settings_json" jsonb NOT NULL,
    "is_active" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_homepage_sections" PRIMARY KEY ("id")
);

CREATE TABLE "homepage_section_items" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "homepage_section_id" uuid NOT NULL,
    "product_id" uuid,
    "category_id" uuid,
    "brand_id" uuid,
    "collection_id" uuid,
    "banner_id" uuid,
    "display_order" integer DEFAULT 0 NOT NULL,
    CONSTRAINT "pk_homepage_section_items" PRIMARY KEY ("id"),
    CONSTRAINT "ck_homepage_section_items_1" CHECK (num_nonnulls(product_id,category_id,brand_id,collection_id,banner_id) = 1)
);

CREATE TABLE "banners" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "title" character varying(200) NOT NULL,
    "subtitle" character varying(500),
    "desktop_image_url" text NOT NULL,
    "mobile_image_url" text,
    "redirect_url" text,
    "starts_at" timestamp with time zone,
    "expires_at" timestamp with time zone,
    "is_active" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_banners" PRIMARY KEY ("id"),
    CONSTRAINT "ck_banners_1" CHECK (starts_at IS NULL OR expires_at IS NULL OR expires_at > starts_at)
);

CREATE TABLE "media_files" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "name" character varying(250) NOT NULL,
    "url" text NOT NULL,
    "content_type" character varying(100) NOT NULL,
    "size_bytes" bigint NOT NULL,
    "uploaded_by" uuid,
    CONSTRAINT "pk_media_files" PRIMARY KEY ("id"),
    CONSTRAINT "ck_media_files_1" CHECK (size_bytes >= 0)
);

CREATE TABLE "wallets" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "user_id" uuid NOT NULL,
    "balance" numeric(18,2) DEFAULT 0 NOT NULL,
    "is_active" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_wallets" PRIMARY KEY ("id"),
    CONSTRAINT "ck_wallets_1" CHECK (balance >= 0)
);

CREATE TABLE "wallet_transactions" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "wallet_id" uuid NOT NULL,
    "type" character varying(20) NOT NULL,
    "amount" numeric(18,2) NOT NULL,
    "balance_after" numeric(18,2) NOT NULL,
    "reference_type" character varying(50),
    "reference_id" uuid,
    "description" text,
    "idempotency_key" character varying(150) NOT NULL,
    CONSTRAINT "pk_wallet_transactions" PRIMARY KEY ("id"),
    CONSTRAINT "ck_wallet_transactions_1" CHECK (type IN ('Credit','Debit','Refund','Adjustment')),
    CONSTRAINT "ck_wallet_transactions_2" CHECK (amount <> 0 AND balance_after >= 0)
);

CREATE TABLE "loyalty_accounts" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "user_id" uuid NOT NULL,
    "available_points" bigint DEFAULT 0 NOT NULL,
    "lifetime_points" bigint DEFAULT 0 NOT NULL,
    CONSTRAINT "pk_loyalty_accounts" PRIMARY KEY ("id"),
    CONSTRAINT "ck_loyalty_accounts_1" CHECK (available_points >= 0 AND lifetime_points >= 0)
);

CREATE TABLE "loyalty_transactions" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "loyalty_account_id" uuid NOT NULL,
    "type" character varying(25) NOT NULL,
    "points" bigint NOT NULL,
    "reference_id" uuid,
    "reference_type" character varying(50),
    "expires_at" timestamp with time zone,
    "description" text,
    "idempotency_key" character varying(150) NOT NULL,
    CONSTRAINT "pk_loyalty_transactions" PRIMARY KEY ("id"),
    CONSTRAINT "ck_loyalty_transactions_1" CHECK (type IN ('Earn','Redeem','Expire','Refund','Adjustment')),
    CONSTRAINT "ck_loyalty_transactions_2" CHECK (points <> 0)
);

CREATE TABLE "gift_cards" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "code_hash" character varying(128) NOT NULL,
    "initial_amount" numeric(18,2) NOT NULL,
    "remaining_amount" numeric(18,2) NOT NULL,
    "purchased_by" uuid,
    "expires_at" timestamp with time zone,
    "status" character varying(20) DEFAULT 'Active' NOT NULL,
    CONSTRAINT "pk_gift_cards" PRIMARY KEY ("id"),
    CONSTRAINT "ck_gift_cards_1" CHECK (initial_amount > 0 AND remaining_amount BETWEEN 0 AND initial_amount),
    CONSTRAINT "ck_gift_cards_2" CHECK (status IN ('Active','Redeemed','Expired','Cancelled'))
);

CREATE TABLE "gift_card_transactions" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "gift_card_id" uuid NOT NULL,
    "user_id" uuid,
    "order_id" uuid,
    "amount" numeric(18,2) NOT NULL,
    "type" character varying(20) NOT NULL,
    "idempotency_key" character varying(150) NOT NULL,
    CONSTRAINT "pk_gift_card_transactions" PRIMARY KEY ("id"),
    CONSTRAINT "ck_gift_card_transactions_1" CHECK (amount <> 0),
    CONSTRAINT "ck_gift_card_transactions_2" CHECK (type IN ('Issue','Redeem','Refund','Adjustment','Expire'))
);

CREATE TABLE "settings" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "group" character varying(100) NOT NULL,
    "key" character varying(150) NOT NULL,
    "value_json" jsonb NOT NULL,
    "updated_by" uuid,
    CONSTRAINT "pk_settings" PRIMARY KEY ("id")
);

CREATE TABLE "tax_rates" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "name" character varying(100) NOT NULL,
    "rate" numeric(18,4) NOT NULL,
    "is_active" boolean DEFAULT true NOT NULL,
    CONSTRAINT "pk_tax_rates" PRIMARY KEY ("id"),
    CONSTRAINT "ck_tax_rates_1" CHECK (rate BETWEEN 0 AND 100)
);

CREATE TABLE "shipping_methods" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "name" character varying(100) NOT NULL,
    "charge" numeric(18,2) NOT NULL,
    "free_shipping_threshold" numeric(18,2),
    "estimated_days" integer,
    "is_active" boolean DEFAULT false NOT NULL,
    CONSTRAINT "pk_shipping_methods" PRIMARY KEY ("id"),
    CONSTRAINT "ck_shipping_methods_1" CHECK (charge >= 0 AND (free_shipping_threshold IS NULL OR free_shipping_threshold >= 0) AND (estimated_days IS NULL OR estimated_days >= 0))
);

CREATE TABLE "notification_templates" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "is_deleted" boolean DEFAULT false NOT NULL,
    "created_by" uuid,
    "updated_by" uuid,
    "code" character varying(100) NOT NULL,
    "channel" character varying(20) NOT NULL,
    "subject" character varying(250),
    "body" text NOT NULL,
    "variables_json" jsonb NOT NULL,
    "is_active" boolean DEFAULT false NOT NULL,
    CONSTRAINT "pk_notification_templates" PRIMARY KEY ("id"),
    CONSTRAINT "ck_notification_templates_1" CHECK (channel IN ('Email','Sms','Push','InApp'))
);

CREATE TABLE "notifications" (
    "id" uuid NOT NULL,
    "created_at" timestamp with time zone DEFAULT now() NOT NULL,
    "updated_at" timestamp with time zone,
    "user_id" uuid NOT NULL,
    "title" character varying(200) NOT NULL,
    "message" text NOT NULL,
    "type" character varying(50) NOT NULL,
    "is_read" boolean DEFAULT false NOT NULL,
    "read_at" timestamp with time zone,
    CONSTRAINT "pk_notifications" PRIMARY KEY ("id")
);

CREATE UNIQUE INDEX "ux_users_normalized_email" ON "users" ("normalized_email");

CREATE INDEX "ix_users_mobile" ON "users" ("mobile");

ALTER TABLE "user_addresses" ADD CONSTRAINT "fk_user_addresses_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_user_addresses_user_id_type_filtered_1" ON "user_addresses" ("user_id", "type") WHERE is_default AND NOT is_deleted;

CREATE INDEX "ix_user_addresses_user_id" ON "user_addresses" ("user_id");

ALTER TABLE "refresh_tokens" ADD CONSTRAINT "fk_refresh_tokens_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "refresh_tokens" ADD CONSTRAINT "fk_refresh_tokens_refresh_tokens_replaced_by_token_id" FOREIGN KEY ("replaced_by_token_id") REFERENCES "refresh_tokens" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_refresh_tokens_token_hash" ON "refresh_tokens" ("token_hash");

CREATE INDEX "ix_refresh_tokens_expires_at" ON "refresh_tokens" ("expires_at");

CREATE INDEX "ix_refresh_tokens_user_id" ON "refresh_tokens" ("user_id");

CREATE INDEX "ix_refresh_tokens_replaced_by_token_id" ON "refresh_tokens" ("replaced_by_token_id");

ALTER TABLE "password_reset_tokens" ADD CONSTRAINT "fk_password_reset_tokens_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_password_reset_tokens_token_hash" ON "password_reset_tokens" ("token_hash");

CREATE INDEX "ix_password_reset_tokens_expires_at" ON "password_reset_tokens" ("expires_at");

CREATE INDEX "ix_password_reset_tokens_user_id" ON "password_reset_tokens" ("user_id");

ALTER TABLE "user_activity_logs" ADD CONSTRAINT "fk_user_activity_logs_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_user_activity_logs_entity_name_entity_id" ON "user_activity_logs" ("entity_name", "entity_id");

CREATE INDEX "ix_user_activity_logs_created_at" ON "user_activity_logs" ("created_at");

CREATE INDEX "ix_user_activity_logs_user_id" ON "user_activity_logs" ("user_id");

ALTER TABLE "categories" ADD CONSTRAINT "fk_categories_categories_parent_id" FOREIGN KEY ("parent_id") REFERENCES "categories" ("id") ON DELETE RESTRICT;

ALTER TABLE "categories" ADD CONSTRAINT "fk_categories_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "categories" ADD CONSTRAINT "fk_categories_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_categories_slug" ON "categories" ("slug");

CREATE INDEX "ix_categories_parent_id_display_order" ON "categories" ("parent_id", "display_order");

CREATE INDEX "ix_categories_created_by" ON "categories" ("created_by");

CREATE INDEX "ix_categories_updated_by" ON "categories" ("updated_by");

ALTER TABLE "brands" ADD CONSTRAINT "fk_brands_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "brands" ADD CONSTRAINT "fk_brands_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_brands_slug" ON "brands" ("slug");

CREATE INDEX "ix_brands_created_by" ON "brands" ("created_by");

CREATE INDEX "ix_brands_updated_by" ON "brands" ("updated_by");

ALTER TABLE "attributes" ADD CONSTRAINT "fk_attributes_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "attributes" ADD CONSTRAINT "fk_attributes_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_attributes_code" ON "attributes" ("code");

CREATE INDEX "ix_attributes_created_by" ON "attributes" ("created_by");

CREATE INDEX "ix_attributes_updated_by" ON "attributes" ("updated_by");

ALTER TABLE "attribute_values" ADD CONSTRAINT "fk_attribute_values_attributes_attribute_id" FOREIGN KEY ("attribute_id") REFERENCES "attributes" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_attribute_values_attribute_id_value" ON "attribute_values" ("attribute_id", "value");

ALTER TABLE "category_attributes" ADD CONSTRAINT "fk_category_attributes_categories_category_id" FOREIGN KEY ("category_id") REFERENCES "categories" ("id") ON DELETE RESTRICT;

ALTER TABLE "category_attributes" ADD CONSTRAINT "fk_category_attributes_attributes_attribute_id" FOREIGN KEY ("attribute_id") REFERENCES "attributes" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_category_attributes_category_id_attribute_id" ON "category_attributes" ("category_id", "attribute_id");

CREATE INDEX "ix_category_attributes_attribute_id" ON "category_attributes" ("attribute_id");

ALTER TABLE "products" ADD CONSTRAINT "fk_products_brands_brand_id" FOREIGN KEY ("brand_id") REFERENCES "brands" ("id") ON DELETE RESTRICT;

ALTER TABLE "products" ADD CONSTRAINT "fk_products_tax_rates_tax_rate_id" FOREIGN KEY ("tax_rate_id") REFERENCES "tax_rates" ("id") ON DELETE RESTRICT;

ALTER TABLE "products" ADD CONSTRAINT "fk_products_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "products" ADD CONSTRAINT "fk_products_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_products_slug" ON "products" ("slug");

CREATE INDEX "ix_products_status_brand_id" ON "products" ("status", "brand_id");

CREATE INDEX "ix_products_brand_id" ON "products" ("brand_id");

CREATE INDEX "ix_products_tax_rate_id" ON "products" ("tax_rate_id");

CREATE INDEX "ix_products_created_by" ON "products" ("created_by");

CREATE INDEX "ix_products_updated_by" ON "products" ("updated_by");

ALTER TABLE "product_categories" ADD CONSTRAINT "fk_product_categories_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_categories" ADD CONSTRAINT "fk_product_categories_categories_category_id" FOREIGN KEY ("category_id") REFERENCES "categories" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_product_categories_product_id_category_id" ON "product_categories" ("product_id", "category_id");

CREATE UNIQUE INDEX "ux_product_categories_product_id_filtered_2" ON "product_categories" ("product_id") WHERE is_primary AND NOT is_deleted;

CREATE INDEX "ix_product_categories_category_id" ON "product_categories" ("category_id");

ALTER TABLE "product_attributes" ADD CONSTRAINT "fk_product_attributes_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_attributes" ADD CONSTRAINT "fk_product_attributes_attributes_attribute_id" FOREIGN KEY ("attribute_id") REFERENCES "attributes" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_attributes" ADD CONSTRAINT "fk_product_attributes_attribute_values_attribute_value_4e9672c4" FOREIGN KEY ("attribute_value_id", "attribute_id") REFERENCES "attribute_values" ("id", "attribute_id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_product_attributes_product_id_attribute_id_attribut_d4581116" ON "product_attributes" ("product_id", "attribute_id", "attribute_value_id") WHERE attribute_value_id IS NOT NULL AND NOT is_deleted;

CREATE UNIQUE INDEX "ux_product_attributes_product_id_attribute_id_filtered_2" ON "product_attributes" ("product_id", "attribute_id") WHERE attribute_value_id IS NULL AND NOT is_deleted;

CREATE INDEX "ix_product_attributes_product_id" ON "product_attributes" ("product_id");

CREATE INDEX "ix_product_attributes_attribute_id" ON "product_attributes" ("attribute_id");

CREATE INDEX "ix_product_attributes_attribute_value_id" ON "product_attributes" ("attribute_value_id");

CREATE INDEX "ix_product_attributes_attribute_value_id_attribute_id" ON "product_attributes" ("attribute_value_id", "attribute_id");

ALTER TABLE "product_variants" ADD CONSTRAINT "fk_product_variants_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_variants" ADD CONSTRAINT "fk_product_variants_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_variants" ADD CONSTRAINT "fk_product_variants_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_product_variants_sku" ON "product_variants" ("sku");

CREATE UNIQUE INDEX "ux_product_variants_barcode_filtered_2" ON "product_variants" ("barcode") WHERE barcode IS NOT NULL;

CREATE UNIQUE INDEX "ux_product_variants_product_id_combination_key" ON "product_variants" ("product_id", "combination_key");

CREATE INDEX "ix_product_variants_created_by" ON "product_variants" ("created_by");

CREATE INDEX "ix_product_variants_updated_by" ON "product_variants" ("updated_by");

ALTER TABLE "product_variant_attributes" ADD CONSTRAINT "fk_product_variant_attributes_product_variants_product_fd3a047f" FOREIGN KEY ("product_variant_id") REFERENCES "product_variants" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_variant_attributes" ADD CONSTRAINT "fk_product_variant_attributes_attributes_attribute_id" FOREIGN KEY ("attribute_id") REFERENCES "attributes" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_variant_attributes" ADD CONSTRAINT "fk_product_variant_attributes_attribute_values_attribu_915cb582" FOREIGN KEY ("attribute_value_id", "attribute_id") REFERENCES "attribute_values" ("id", "attribute_id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_product_variant_attributes_product_variant_id_attribute_id" ON "product_variant_attributes" ("product_variant_id", "attribute_id");

CREATE INDEX "ix_product_variant_attributes_attribute_id" ON "product_variant_attributes" ("attribute_id");

CREATE INDEX "ix_product_variant_attributes_attribute_value_id" ON "product_variant_attributes" ("attribute_value_id");

CREATE INDEX "ix_product_variant_attributes_attribute_value_id_attribute_id" ON "product_variant_attributes" ("attribute_value_id", "attribute_id");

ALTER TABLE "product_images" ADD CONSTRAINT "fk_product_images_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_images" ADD CONSTRAINT "fk_product_images_product_variants_product_variant_id__6980278a" FOREIGN KEY ("product_variant_id", "product_id") REFERENCES "product_variants" ("id", "product_id") ON DELETE RESTRICT;

CREATE INDEX "ix_product_images_product_id_display_order" ON "product_images" ("product_id", "display_order");

CREATE UNIQUE INDEX "ux_product_images_product_id_filtered_2" ON "product_images" ("product_id") WHERE product_variant_id IS NULL AND is_primary AND NOT is_deleted;

CREATE UNIQUE INDEX "ux_product_images_product_variant_id_filtered_3" ON "product_images" ("product_variant_id") WHERE product_variant_id IS NOT NULL AND is_primary AND NOT is_deleted;

CREATE INDEX "ix_product_images_product_variant_id" ON "product_images" ("product_variant_id");

CREATE INDEX "ix_product_images_product_variant_id_product_id" ON "product_images" ("product_variant_id", "product_id");

ALTER TABLE "inventory" ADD CONSTRAINT "fk_inventory_product_variants_product_variant_id" FOREIGN KEY ("product_variant_id") REFERENCES "product_variants" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_inventory_product_variant_id" ON "inventory" ("product_variant_id");

ALTER TABLE "inventory_transactions" ADD CONSTRAINT "fk_inventory_transactions_product_variants_product_variant_id" FOREIGN KEY ("product_variant_id") REFERENCES "product_variants" ("id") ON DELETE RESTRICT;

ALTER TABLE "inventory_transactions" ADD CONSTRAINT "fk_inventory_transactions_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_inventory_transactions_product_variant_id_created_at" ON "inventory_transactions" ("product_variant_id", "created_at");

CREATE INDEX "ix_inventory_transactions_reference_type_reference_id" ON "inventory_transactions" ("reference_type", "reference_id");

CREATE INDEX "ix_inventory_transactions_created_by" ON "inventory_transactions" ("created_by");

ALTER TABLE "carts" ADD CONSTRAINT "fk_carts_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "carts" ADD CONSTRAINT "fk_carts_coupons_coupon_id" FOREIGN KEY ("coupon_id") REFERENCES "coupons" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_carts_user_id_filtered_1" ON "carts" ("user_id") WHERE user_id IS NOT NULL AND status = 'Active';

CREATE UNIQUE INDEX "ux_carts_session_id_filtered_2" ON "carts" ("session_id") WHERE session_id IS NOT NULL AND status = 'Active';

CREATE INDEX "ix_carts_user_id" ON "carts" ("user_id");

CREATE INDEX "ix_carts_coupon_id" ON "carts" ("coupon_id");

ALTER TABLE "cart_items" ADD CONSTRAINT "fk_cart_items_carts_cart_id" FOREIGN KEY ("cart_id") REFERENCES "carts" ("id") ON DELETE RESTRICT;

ALTER TABLE "cart_items" ADD CONSTRAINT "fk_cart_items_product_variants_product_variant_id" FOREIGN KEY ("product_variant_id") REFERENCES "product_variants" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_cart_items_cart_id_product_variant_id" ON "cart_items" ("cart_id", "product_variant_id");

CREATE INDEX "ix_cart_items_product_variant_id" ON "cart_items" ("product_variant_id");

ALTER TABLE "wishlists" ADD CONSTRAINT "fk_wishlists_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "wishlists" ADD CONSTRAINT "fk_wishlists_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_wishlists_user_id_product_id" ON "wishlists" ("user_id", "product_id");

CREATE INDEX "ix_wishlists_product_id" ON "wishlists" ("product_id");

ALTER TABLE "recently_viewed_products" ADD CONSTRAINT "fk_recently_viewed_products_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "recently_viewed_products" ADD CONSTRAINT "fk_recently_viewed_products_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_recently_viewed_products_user_id_product_id" ON "recently_viewed_products" ("user_id", "product_id");

CREATE INDEX "ix_recently_viewed_products_user_id_viewed_at" ON "recently_viewed_products" ("user_id", "viewed_at");

CREATE INDEX "ix_recently_viewed_products_product_id" ON "recently_viewed_products" ("product_id");

ALTER TABLE "product_comparisons" ADD CONSTRAINT "fk_product_comparisons_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_comparisons" ADD CONSTRAINT "fk_product_comparisons_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_product_comparisons_user_id_product_id" ON "product_comparisons" ("user_id", "product_id");

CREATE INDEX "ix_product_comparisons_product_id" ON "product_comparisons" ("product_id");

ALTER TABLE "product_reviews" ADD CONSTRAINT "fk_product_reviews_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_reviews" ADD CONSTRAINT "fk_product_reviews_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_reviews" ADD CONSTRAINT "fk_product_reviews_order_items_order_item_id" FOREIGN KEY ("order_item_id") REFERENCES "order_items" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_product_reviews_user_id_product_id" ON "product_reviews" ("user_id", "product_id");

CREATE INDEX "ix_product_reviews_product_id_status" ON "product_reviews" ("product_id", "status");

CREATE INDEX "ix_product_reviews_order_item_id" ON "product_reviews" ("order_item_id");

ALTER TABLE "product_review_images" ADD CONSTRAINT "fk_product_review_images_product_reviews_product_review_id" FOREIGN KEY ("product_review_id") REFERENCES "product_reviews" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_product_review_images_product_review_id" ON "product_review_images" ("product_review_id");

ALTER TABLE "orders" ADD CONSTRAINT "fk_orders_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_orders_order_number" ON "orders" ("order_number");

CREATE INDEX "ix_orders_user_id_placed_at" ON "orders" ("user_id", "placed_at");

CREATE INDEX "ix_orders_order_status_placed_at" ON "orders" ("order_status", "placed_at");

ALTER TABLE "order_items" ADD CONSTRAINT "fk_order_items_orders_order_id" FOREIGN KEY ("order_id") REFERENCES "orders" ("id") ON DELETE RESTRICT;

ALTER TABLE "order_items" ADD CONSTRAINT "fk_order_items_product_variants_product_variant_id" FOREIGN KEY ("product_variant_id") REFERENCES "product_variants" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_order_items_order_id" ON "order_items" ("order_id");

CREATE INDEX "ix_order_items_product_variant_id" ON "order_items" ("product_variant_id");

ALTER TABLE "order_addresses" ADD CONSTRAINT "fk_order_addresses_orders_order_id" FOREIGN KEY ("order_id") REFERENCES "orders" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_order_addresses_order_id_type" ON "order_addresses" ("order_id", "type");

ALTER TABLE "order_status_history" ADD CONSTRAINT "fk_order_status_history_orders_order_id" FOREIGN KEY ("order_id") REFERENCES "orders" ("id") ON DELETE RESTRICT;

ALTER TABLE "order_status_history" ADD CONSTRAINT "fk_order_status_history_users_changed_by" FOREIGN KEY ("changed_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_order_status_history_order_id_created_at" ON "order_status_history" ("order_id", "created_at");

CREATE INDEX "ix_order_status_history_changed_by" ON "order_status_history" ("changed_by");

ALTER TABLE "order_notes" ADD CONSTRAINT "fk_order_notes_orders_order_id" FOREIGN KEY ("order_id") REFERENCES "orders" ("id") ON DELETE RESTRICT;

ALTER TABLE "order_notes" ADD CONSTRAINT "fk_order_notes_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_order_notes_order_id" ON "order_notes" ("order_id");

CREATE INDEX "ix_order_notes_user_id" ON "order_notes" ("user_id");

ALTER TABLE "payments" ADD CONSTRAINT "fk_payments_orders_order_id" FOREIGN KEY ("order_id") REFERENCES "orders" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_payments_gateway_transaction_id_filtered_1" ON "payments" ("gateway", "transaction_id") WHERE transaction_id IS NOT NULL;

CREATE UNIQUE INDEX "ux_payments_gateway_gateway_order_id_filtered_2" ON "payments" ("gateway", "gateway_order_id") WHERE gateway_order_id IS NOT NULL;

CREATE INDEX "ix_payments_order_id" ON "payments" ("order_id");

ALTER TABLE "payment_transactions" ADD CONSTRAINT "fk_payment_transactions_payments_payment_id" FOREIGN KEY ("payment_id") REFERENCES "payments" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_payment_transactions_payment_id_type_gateway_refere_d69371e2" ON "payment_transactions" ("payment_id", "type", "gateway_reference") WHERE gateway_reference IS NOT NULL;

CREATE INDEX "ix_payment_transactions_payment_id" ON "payment_transactions" ("payment_id");

ALTER TABLE "shipments" ADD CONSTRAINT "fk_shipments_orders_order_id" FOREIGN KEY ("order_id") REFERENCES "orders" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_shipments_courier_awb_filtered_1" ON "shipments" ("courier", "awb") WHERE awb IS NOT NULL;

CREATE INDEX "ix_shipments_order_id" ON "shipments" ("order_id");

ALTER TABLE "shipment_items" ADD CONSTRAINT "fk_shipment_items_shipments_shipment_id" FOREIGN KEY ("shipment_id") REFERENCES "shipments" ("id") ON DELETE RESTRICT;

ALTER TABLE "shipment_items" ADD CONSTRAINT "fk_shipment_items_order_items_order_item_id" FOREIGN KEY ("order_item_id") REFERENCES "order_items" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_shipment_items_shipment_id_order_item_id" ON "shipment_items" ("shipment_id", "order_item_id");

CREATE INDEX "ix_shipment_items_order_item_id" ON "shipment_items" ("order_item_id");

ALTER TABLE "shipment_tracking_history" ADD CONSTRAINT "fk_shipment_tracking_history_shipments_shipment_id" FOREIGN KEY ("shipment_id") REFERENCES "shipments" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_shipment_tracking_history_shipment_id_event_at" ON "shipment_tracking_history" ("shipment_id", "event_at");

ALTER TABLE "invoices" ADD CONSTRAINT "fk_invoices_orders_order_id" FOREIGN KEY ("order_id") REFERENCES "orders" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_invoices_invoice_number" ON "invoices" ("invoice_number");

CREATE INDEX "ix_invoices_order_id" ON "invoices" ("order_id");

ALTER TABLE "return_requests" ADD CONSTRAINT "fk_return_requests_orders_order_id" FOREIGN KEY ("order_id") REFERENCES "orders" ("id") ON DELETE RESTRICT;

ALTER TABLE "return_requests" ADD CONSTRAINT "fk_return_requests_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "return_requests" ADD CONSTRAINT "fk_return_requests_users_approved_by" FOREIGN KEY ("approved_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_return_requests_return_number" ON "return_requests" ("return_number");

CREATE INDEX "ix_return_requests_status_requested_at" ON "return_requests" ("status", "requested_at");

CREATE INDEX "ix_return_requests_order_id" ON "return_requests" ("order_id");

CREATE INDEX "ix_return_requests_user_id" ON "return_requests" ("user_id");

CREATE INDEX "ix_return_requests_approved_by" ON "return_requests" ("approved_by");

ALTER TABLE "return_items" ADD CONSTRAINT "fk_return_items_return_requests_return_request_id" FOREIGN KEY ("return_request_id") REFERENCES "return_requests" ("id") ON DELETE RESTRICT;

ALTER TABLE "return_items" ADD CONSTRAINT "fk_return_items_order_items_order_item_id" FOREIGN KEY ("order_item_id") REFERENCES "order_items" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_return_items_return_request_id_order_item_id" ON "return_items" ("return_request_id", "order_item_id");

CREATE INDEX "ix_return_items_order_item_id" ON "return_items" ("order_item_id");

ALTER TABLE "return_images" ADD CONSTRAINT "fk_return_images_return_requests_return_request_id" FOREIGN KEY ("return_request_id") REFERENCES "return_requests" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_return_images_return_request_id" ON "return_images" ("return_request_id");

ALTER TABLE "refunds" ADD CONSTRAINT "fk_refunds_return_requests_return_request_id" FOREIGN KEY ("return_request_id") REFERENCES "return_requests" ("id") ON DELETE RESTRICT;

ALTER TABLE "refunds" ADD CONSTRAINT "fk_refunds_payments_payment_id" FOREIGN KEY ("payment_id") REFERENCES "payments" ("id") ON DELETE RESTRICT;

ALTER TABLE "refunds" ADD CONSTRAINT "fk_refunds_users_approved_by" FOREIGN KEY ("approved_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_refunds_payment_id_gateway_refund_id_filtered_1" ON "refunds" ("payment_id", "gateway_refund_id") WHERE gateway_refund_id IS NOT NULL;

CREATE INDEX "ix_refunds_return_request_id" ON "refunds" ("return_request_id");

CREATE INDEX "ix_refunds_payment_id" ON "refunds" ("payment_id");

CREATE INDEX "ix_refunds_approved_by" ON "refunds" ("approved_by");

ALTER TABLE "coupons" ADD CONSTRAINT "fk_coupons_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "coupons" ADD CONSTRAINT "fk_coupons_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_coupons_code" ON "coupons" ("code");

CREATE INDEX "ix_coupons_created_by" ON "coupons" ("created_by");

CREATE INDEX "ix_coupons_updated_by" ON "coupons" ("updated_by");

ALTER TABLE "coupon_products" ADD CONSTRAINT "fk_coupon_products_coupons_coupon_id" FOREIGN KEY ("coupon_id") REFERENCES "coupons" ("id") ON DELETE RESTRICT;

ALTER TABLE "coupon_products" ADD CONSTRAINT "fk_coupon_products_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_coupon_products_coupon_id_product_id" ON "coupon_products" ("coupon_id", "product_id");

CREATE INDEX "ix_coupon_products_product_id" ON "coupon_products" ("product_id");

ALTER TABLE "coupon_categories" ADD CONSTRAINT "fk_coupon_categories_coupons_coupon_id" FOREIGN KEY ("coupon_id") REFERENCES "coupons" ("id") ON DELETE RESTRICT;

ALTER TABLE "coupon_categories" ADD CONSTRAINT "fk_coupon_categories_categories_category_id" FOREIGN KEY ("category_id") REFERENCES "categories" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_coupon_categories_coupon_id_category_id" ON "coupon_categories" ("coupon_id", "category_id");

CREATE INDEX "ix_coupon_categories_category_id" ON "coupon_categories" ("category_id");

ALTER TABLE "coupon_usages" ADD CONSTRAINT "fk_coupon_usages_coupons_coupon_id" FOREIGN KEY ("coupon_id") REFERENCES "coupons" ("id") ON DELETE RESTRICT;

ALTER TABLE "coupon_usages" ADD CONSTRAINT "fk_coupon_usages_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "coupon_usages" ADD CONSTRAINT "fk_coupon_usages_orders_order_id" FOREIGN KEY ("order_id") REFERENCES "orders" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_coupon_usages_coupon_id_order_id" ON "coupon_usages" ("coupon_id", "order_id");

CREATE INDEX "ix_coupon_usages_coupon_id_user_id" ON "coupon_usages" ("coupon_id", "user_id");

CREATE INDEX "ix_coupon_usages_user_id" ON "coupon_usages" ("user_id");

CREATE INDEX "ix_coupon_usages_order_id" ON "coupon_usages" ("order_id");

ALTER TABLE "collections" ADD CONSTRAINT "fk_collections_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "collections" ADD CONSTRAINT "fk_collections_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_collections_slug" ON "collections" ("slug");

CREATE INDEX "ix_collections_created_by" ON "collections" ("created_by");

CREATE INDEX "ix_collections_updated_by" ON "collections" ("updated_by");

ALTER TABLE "collection_products" ADD CONSTRAINT "fk_collection_products_collections_collection_id" FOREIGN KEY ("collection_id") REFERENCES "collections" ("id") ON DELETE RESTRICT;

ALTER TABLE "collection_products" ADD CONSTRAINT "fk_collection_products_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_collection_products_collection_id_product_id" ON "collection_products" ("collection_id", "product_id");

CREATE INDEX "ix_collection_products_product_id" ON "collection_products" ("product_id");

ALTER TABLE "product_bundles" ADD CONSTRAINT "fk_product_bundles_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_bundles" ADD CONSTRAINT "fk_product_bundles_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_bundles" ADD CONSTRAINT "fk_product_bundles_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_product_bundles_product_id" ON "product_bundles" ("product_id");

CREATE INDEX "ix_product_bundles_created_by" ON "product_bundles" ("created_by");

CREATE INDEX "ix_product_bundles_updated_by" ON "product_bundles" ("updated_by");

ALTER TABLE "product_bundle_items" ADD CONSTRAINT "fk_product_bundle_items_product_bundles_product_bundle_id" FOREIGN KEY ("product_bundle_id") REFERENCES "product_bundles" ("id") ON DELETE RESTRICT;

ALTER TABLE "product_bundle_items" ADD CONSTRAINT "fk_product_bundle_items_product_variants_product_variant_id" FOREIGN KEY ("product_variant_id") REFERENCES "product_variants" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_product_bundle_items_product_bundle_id_product_variant_id" ON "product_bundle_items" ("product_bundle_id", "product_variant_id");

CREATE INDEX "ix_product_bundle_items_product_variant_id" ON "product_bundle_items" ("product_variant_id");

ALTER TABLE "homepage_sections" ADD CONSTRAINT "fk_homepage_sections_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "homepage_sections" ADD CONSTRAINT "fk_homepage_sections_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_homepage_sections_is_active_display_order" ON "homepage_sections" ("is_active", "display_order");

CREATE INDEX "ix_homepage_sections_created_by" ON "homepage_sections" ("created_by");

CREATE INDEX "ix_homepage_sections_updated_by" ON "homepage_sections" ("updated_by");

ALTER TABLE "homepage_section_items" ADD CONSTRAINT "fk_homepage_section_items_homepage_sections_homepage_section_id" FOREIGN KEY ("homepage_section_id") REFERENCES "homepage_sections" ("id") ON DELETE RESTRICT;

ALTER TABLE "homepage_section_items" ADD CONSTRAINT "fk_homepage_section_items_products_product_id" FOREIGN KEY ("product_id") REFERENCES "products" ("id") ON DELETE RESTRICT;

ALTER TABLE "homepage_section_items" ADD CONSTRAINT "fk_homepage_section_items_categories_category_id" FOREIGN KEY ("category_id") REFERENCES "categories" ("id") ON DELETE RESTRICT;

ALTER TABLE "homepage_section_items" ADD CONSTRAINT "fk_homepage_section_items_brands_brand_id" FOREIGN KEY ("brand_id") REFERENCES "brands" ("id") ON DELETE RESTRICT;

ALTER TABLE "homepage_section_items" ADD CONSTRAINT "fk_homepage_section_items_collections_collection_id" FOREIGN KEY ("collection_id") REFERENCES "collections" ("id") ON DELETE RESTRICT;

ALTER TABLE "homepage_section_items" ADD CONSTRAINT "fk_homepage_section_items_banners_banner_id" FOREIGN KEY ("banner_id") REFERENCES "banners" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_homepage_section_items_homepage_section_id_display_order" ON "homepage_section_items" ("homepage_section_id", "display_order");

CREATE INDEX "ix_homepage_section_items_product_id" ON "homepage_section_items" ("product_id");

CREATE INDEX "ix_homepage_section_items_category_id" ON "homepage_section_items" ("category_id");

CREATE INDEX "ix_homepage_section_items_brand_id" ON "homepage_section_items" ("brand_id");

CREATE INDEX "ix_homepage_section_items_collection_id" ON "homepage_section_items" ("collection_id");

CREATE INDEX "ix_homepage_section_items_banner_id" ON "homepage_section_items" ("banner_id");

ALTER TABLE "banners" ADD CONSTRAINT "fk_banners_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "banners" ADD CONSTRAINT "fk_banners_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_banners_created_by" ON "banners" ("created_by");

CREATE INDEX "ix_banners_updated_by" ON "banners" ("updated_by");

ALTER TABLE "media_files" ADD CONSTRAINT "fk_media_files_users_uploaded_by" FOREIGN KEY ("uploaded_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_media_files_uploaded_by" ON "media_files" ("uploaded_by");

ALTER TABLE "wallets" ADD CONSTRAINT "fk_wallets_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_wallets_user_id" ON "wallets" ("user_id");

ALTER TABLE "wallet_transactions" ADD CONSTRAINT "fk_wallet_transactions_wallets_wallet_id" FOREIGN KEY ("wallet_id") REFERENCES "wallets" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_wallet_transactions_idempotency_key" ON "wallet_transactions" ("idempotency_key");

CREATE INDEX "ix_wallet_transactions_wallet_id_created_at" ON "wallet_transactions" ("wallet_id", "created_at");

ALTER TABLE "loyalty_accounts" ADD CONSTRAINT "fk_loyalty_accounts_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_loyalty_accounts_user_id" ON "loyalty_accounts" ("user_id");

ALTER TABLE "loyalty_transactions" ADD CONSTRAINT "fk_loyalty_transactions_loyalty_accounts_loyalty_account_id" FOREIGN KEY ("loyalty_account_id") REFERENCES "loyalty_accounts" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_loyalty_transactions_idempotency_key" ON "loyalty_transactions" ("idempotency_key");

CREATE INDEX "ix_loyalty_transactions_loyalty_account_id_created_at" ON "loyalty_transactions" ("loyalty_account_id", "created_at");

ALTER TABLE "gift_cards" ADD CONSTRAINT "fk_gift_cards_users_purchased_by" FOREIGN KEY ("purchased_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_gift_cards_code_hash" ON "gift_cards" ("code_hash");

CREATE INDEX "ix_gift_cards_purchased_by" ON "gift_cards" ("purchased_by");

ALTER TABLE "gift_card_transactions" ADD CONSTRAINT "fk_gift_card_transactions_gift_cards_gift_card_id" FOREIGN KEY ("gift_card_id") REFERENCES "gift_cards" ("id") ON DELETE RESTRICT;

ALTER TABLE "gift_card_transactions" ADD CONSTRAINT "fk_gift_card_transactions_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "gift_card_transactions" ADD CONSTRAINT "fk_gift_card_transactions_orders_order_id" FOREIGN KEY ("order_id") REFERENCES "orders" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_gift_card_transactions_idempotency_key" ON "gift_card_transactions" ("idempotency_key");

CREATE INDEX "ix_gift_card_transactions_gift_card_id_created_at" ON "gift_card_transactions" ("gift_card_id", "created_at");

CREATE INDEX "ix_gift_card_transactions_user_id" ON "gift_card_transactions" ("user_id");

CREATE INDEX "ix_gift_card_transactions_order_id" ON "gift_card_transactions" ("order_id");

ALTER TABLE "settings" ADD CONSTRAINT "fk_settings_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_settings_group_key" ON "settings" ("group", "key");

CREATE INDEX "ix_settings_updated_by" ON "settings" ("updated_by");

ALTER TABLE "tax_rates" ADD CONSTRAINT "fk_tax_rates_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "tax_rates" ADD CONSTRAINT "fk_tax_rates_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_tax_rates_name" ON "tax_rates" ("name");

CREATE INDEX "ix_tax_rates_created_by" ON "tax_rates" ("created_by");

CREATE INDEX "ix_tax_rates_updated_by" ON "tax_rates" ("updated_by");

ALTER TABLE "shipping_methods" ADD CONSTRAINT "fk_shipping_methods_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "shipping_methods" ADD CONSTRAINT "fk_shipping_methods_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_shipping_methods_name" ON "shipping_methods" ("name");

CREATE INDEX "ix_shipping_methods_created_by" ON "shipping_methods" ("created_by");

CREATE INDEX "ix_shipping_methods_updated_by" ON "shipping_methods" ("updated_by");

ALTER TABLE "notification_templates" ADD CONSTRAINT "fk_notification_templates_users_created_by" FOREIGN KEY ("created_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

ALTER TABLE "notification_templates" ADD CONSTRAINT "fk_notification_templates_users_updated_by" FOREIGN KEY ("updated_by") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE UNIQUE INDEX "ux_notification_templates_code_channel" ON "notification_templates" ("code", "channel");

CREATE INDEX "ix_notification_templates_created_by" ON "notification_templates" ("created_by");

CREATE INDEX "ix_notification_templates_updated_by" ON "notification_templates" ("updated_by");

ALTER TABLE "notifications" ADD CONSTRAINT "fk_notifications_users_user_id" FOREIGN KEY ("user_id") REFERENCES "users" ("id") ON DELETE RESTRICT;

CREATE INDEX "ix_notifications_user_id_is_read_created_at" ON "notifications" ("user_id", "is_read", "created_at");

INSERT INTO "settings" ("id", "group", "key", "value_json", "created_at") VALUES ('10000000-0000-4000-8000-000000000001', 'Store', 'Currency', '"INR"', '2026-11-28T00:00:00+00:00');

INSERT INTO "settings" ("id", "group", "key", "value_json", "created_at") VALUES ('10000000-0000-4000-8000-000000000002', 'Store', 'Country', '"IN"', '2026-11-28T00:00:00+00:00');

INSERT INTO "settings" ("id", "group", "key", "value_json", "created_at") VALUES ('10000000-0000-4000-8000-000000000003', 'Store', 'BrandName', '"ELVORYSA"', '2026-11-28T00:00:00+00:00');

INSERT INTO "settings" ("id", "group", "key", "value_json", "created_at") VALUES ('10000000-0000-4000-8000-000000000004', 'Payments', 'OnlineEnabled', 'false', '2026-11-28T00:00:00+00:00');

INSERT INTO "settings" ("id", "group", "key", "value_json", "created_at") VALUES ('10000000-0000-4000-8000-000000000005', 'Rewards', 'Enabled', 'false', '2026-11-28T00:00:00+00:00');

INSERT INTO "notification_templates" ("id", "code", "channel", "subject", "body", "variables_json", "is_active", "is_deleted", "created_at") VALUES ('10000000-0000-4000-8000-000000000006', 'WELCOME', 'Email', 'Welcome to ELVORYSA', 'Welcome {{FirstName}}.', '["FirstName"]', false, false, '2026-11-28T00:00:00+00:00');

INSERT INTO "notification_templates" ("id", "code", "channel", "subject", "body", "variables_json", "is_active", "is_deleted", "created_at") VALUES ('10000000-0000-4000-8000-000000000007', 'PASSWORD_RESET', 'Email', 'Reset your password', 'Use this link to reset your password: {{ResetUrl}}', '["ResetUrl"]', false, false, '2026-11-28T00:00:00+00:00');

INSERT INTO "notification_templates" ("id", "code", "channel", "subject", "body", "variables_json", "is_active", "is_deleted", "created_at") VALUES ('10000000-0000-4000-8000-000000000008', 'ORDER_CONFIRMED', 'Email', 'Order {{OrderNumber}} confirmed', 'Your order {{OrderNumber}} is confirmed.', '["OrderNumber"]', false, false, '2026-11-28T00:00:00+00:00');

CREATE VIEW "vw_sales_daily" AS SELECT (placed_at AT TIME ZONE 'Asia/Kolkata')::date AS sale_date, currency, count(*) AS order_count, sum(subtotal) AS subtotal, sum(discount) AS discount, sum(tax) AS tax, sum(grand_total) AS payable_amount FROM orders WHERE order_status NOT IN ('Pending','Cancelled') GROUP BY 1,2;

CREATE VIEW "vw_inventory_status" AS SELECT v.id AS product_variant_id, v.sku, p.name AS product_name, i.quantity, i.reserved_quantity, i.available_quantity, i.low_stock_threshold, (i.available_quantity <= i.low_stock_threshold) AS is_low_stock FROM inventory i JOIN product_variants v ON v.id=i.product_variant_id JOIN products p ON p.id=v.product_id WHERE NOT i.is_deleted AND NOT v.is_deleted AND NOT p.is_deleted;

CREATE VIEW "vw_product_sales" AS SELECT oi.product_variant_id, oi.sku, oi.product_name, sum(oi.quantity) AS ordered_quantity, sum(oi.total) AS ordered_total FROM order_items oi JOIN orders o ON o.id=oi.order_id WHERE o.order_status NOT IN ('Pending','Cancelled') GROUP BY 1,2,3;

CREATE VIEW "vw_customer_orders" AS SELECT user_id, count(*) AS order_count, sum(grand_total) AS payable_amount, max(placed_at) AS last_order_at FROM orders WHERE user_id IS NOT NULL AND order_status NOT IN ('Pending','Cancelled') GROUP BY user_id;
""");

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
DROP VIEW "vw_sales_daily";
DROP VIEW "vw_inventory_status";
DROP VIEW "vw_product_sales";
DROP VIEW "vw_customer_orders";
ALTER TABLE "user_addresses" DROP CONSTRAINT "fk_user_addresses_users_user_id";
ALTER TABLE "refresh_tokens" DROP CONSTRAINT "fk_refresh_tokens_users_user_id";
ALTER TABLE "refresh_tokens" DROP CONSTRAINT "fk_refresh_tokens_refresh_tokens_replaced_by_token_id";
ALTER TABLE "password_reset_tokens" DROP CONSTRAINT "fk_password_reset_tokens_users_user_id";
ALTER TABLE "user_activity_logs" DROP CONSTRAINT "fk_user_activity_logs_users_user_id";
ALTER TABLE "categories" DROP CONSTRAINT "fk_categories_categories_parent_id";
ALTER TABLE "categories" DROP CONSTRAINT "fk_categories_users_created_by";
ALTER TABLE "categories" DROP CONSTRAINT "fk_categories_users_updated_by";
ALTER TABLE "brands" DROP CONSTRAINT "fk_brands_users_created_by";
ALTER TABLE "brands" DROP CONSTRAINT "fk_brands_users_updated_by";
ALTER TABLE "attributes" DROP CONSTRAINT "fk_attributes_users_created_by";
ALTER TABLE "attributes" DROP CONSTRAINT "fk_attributes_users_updated_by";
ALTER TABLE "attribute_values" DROP CONSTRAINT "fk_attribute_values_attributes_attribute_id";
ALTER TABLE "category_attributes" DROP CONSTRAINT "fk_category_attributes_categories_category_id";
ALTER TABLE "category_attributes" DROP CONSTRAINT "fk_category_attributes_attributes_attribute_id";
ALTER TABLE "products" DROP CONSTRAINT "fk_products_brands_brand_id";
ALTER TABLE "products" DROP CONSTRAINT "fk_products_tax_rates_tax_rate_id";
ALTER TABLE "products" DROP CONSTRAINT "fk_products_users_created_by";
ALTER TABLE "products" DROP CONSTRAINT "fk_products_users_updated_by";
ALTER TABLE "product_categories" DROP CONSTRAINT "fk_product_categories_products_product_id";
ALTER TABLE "product_categories" DROP CONSTRAINT "fk_product_categories_categories_category_id";
ALTER TABLE "product_attributes" DROP CONSTRAINT "fk_product_attributes_products_product_id";
ALTER TABLE "product_attributes" DROP CONSTRAINT "fk_product_attributes_attributes_attribute_id";
ALTER TABLE "product_attributes" DROP CONSTRAINT "fk_product_attributes_attribute_values_attribute_value_4e9672c4";
ALTER TABLE "product_variants" DROP CONSTRAINT "fk_product_variants_products_product_id";
ALTER TABLE "product_variants" DROP CONSTRAINT "fk_product_variants_users_created_by";
ALTER TABLE "product_variants" DROP CONSTRAINT "fk_product_variants_users_updated_by";
ALTER TABLE "product_variant_attributes" DROP CONSTRAINT "fk_product_variant_attributes_product_variants_product_fd3a047f";
ALTER TABLE "product_variant_attributes" DROP CONSTRAINT "fk_product_variant_attributes_attributes_attribute_id";
ALTER TABLE "product_variant_attributes" DROP CONSTRAINT "fk_product_variant_attributes_attribute_values_attribu_915cb582";
ALTER TABLE "product_images" DROP CONSTRAINT "fk_product_images_products_product_id";
ALTER TABLE "product_images" DROP CONSTRAINT "fk_product_images_product_variants_product_variant_id__6980278a";
ALTER TABLE "inventory" DROP CONSTRAINT "fk_inventory_product_variants_product_variant_id";
ALTER TABLE "inventory_transactions" DROP CONSTRAINT "fk_inventory_transactions_product_variants_product_variant_id";
ALTER TABLE "inventory_transactions" DROP CONSTRAINT "fk_inventory_transactions_users_created_by";
ALTER TABLE "carts" DROP CONSTRAINT "fk_carts_users_user_id";
ALTER TABLE "carts" DROP CONSTRAINT "fk_carts_coupons_coupon_id";
ALTER TABLE "cart_items" DROP CONSTRAINT "fk_cart_items_carts_cart_id";
ALTER TABLE "cart_items" DROP CONSTRAINT "fk_cart_items_product_variants_product_variant_id";
ALTER TABLE "wishlists" DROP CONSTRAINT "fk_wishlists_users_user_id";
ALTER TABLE "wishlists" DROP CONSTRAINT "fk_wishlists_products_product_id";
ALTER TABLE "recently_viewed_products" DROP CONSTRAINT "fk_recently_viewed_products_users_user_id";
ALTER TABLE "recently_viewed_products" DROP CONSTRAINT "fk_recently_viewed_products_products_product_id";
ALTER TABLE "product_comparisons" DROP CONSTRAINT "fk_product_comparisons_users_user_id";
ALTER TABLE "product_comparisons" DROP CONSTRAINT "fk_product_comparisons_products_product_id";
ALTER TABLE "product_reviews" DROP CONSTRAINT "fk_product_reviews_users_user_id";
ALTER TABLE "product_reviews" DROP CONSTRAINT "fk_product_reviews_products_product_id";
ALTER TABLE "product_reviews" DROP CONSTRAINT "fk_product_reviews_order_items_order_item_id";
ALTER TABLE "product_review_images" DROP CONSTRAINT "fk_product_review_images_product_reviews_product_review_id";
ALTER TABLE "orders" DROP CONSTRAINT "fk_orders_users_user_id";
ALTER TABLE "order_items" DROP CONSTRAINT "fk_order_items_orders_order_id";
ALTER TABLE "order_items" DROP CONSTRAINT "fk_order_items_product_variants_product_variant_id";
ALTER TABLE "order_addresses" DROP CONSTRAINT "fk_order_addresses_orders_order_id";
ALTER TABLE "order_status_history" DROP CONSTRAINT "fk_order_status_history_orders_order_id";
ALTER TABLE "order_status_history" DROP CONSTRAINT "fk_order_status_history_users_changed_by";
ALTER TABLE "order_notes" DROP CONSTRAINT "fk_order_notes_orders_order_id";
ALTER TABLE "order_notes" DROP CONSTRAINT "fk_order_notes_users_user_id";
ALTER TABLE "payments" DROP CONSTRAINT "fk_payments_orders_order_id";
ALTER TABLE "payment_transactions" DROP CONSTRAINT "fk_payment_transactions_payments_payment_id";
ALTER TABLE "shipments" DROP CONSTRAINT "fk_shipments_orders_order_id";
ALTER TABLE "shipment_items" DROP CONSTRAINT "fk_shipment_items_shipments_shipment_id";
ALTER TABLE "shipment_items" DROP CONSTRAINT "fk_shipment_items_order_items_order_item_id";
ALTER TABLE "shipment_tracking_history" DROP CONSTRAINT "fk_shipment_tracking_history_shipments_shipment_id";
ALTER TABLE "invoices" DROP CONSTRAINT "fk_invoices_orders_order_id";
ALTER TABLE "return_requests" DROP CONSTRAINT "fk_return_requests_orders_order_id";
ALTER TABLE "return_requests" DROP CONSTRAINT "fk_return_requests_users_user_id";
ALTER TABLE "return_requests" DROP CONSTRAINT "fk_return_requests_users_approved_by";
ALTER TABLE "return_items" DROP CONSTRAINT "fk_return_items_return_requests_return_request_id";
ALTER TABLE "return_items" DROP CONSTRAINT "fk_return_items_order_items_order_item_id";
ALTER TABLE "return_images" DROP CONSTRAINT "fk_return_images_return_requests_return_request_id";
ALTER TABLE "refunds" DROP CONSTRAINT "fk_refunds_return_requests_return_request_id";
ALTER TABLE "refunds" DROP CONSTRAINT "fk_refunds_payments_payment_id";
ALTER TABLE "refunds" DROP CONSTRAINT "fk_refunds_users_approved_by";
ALTER TABLE "coupons" DROP CONSTRAINT "fk_coupons_users_created_by";
ALTER TABLE "coupons" DROP CONSTRAINT "fk_coupons_users_updated_by";
ALTER TABLE "coupon_products" DROP CONSTRAINT "fk_coupon_products_coupons_coupon_id";
ALTER TABLE "coupon_products" DROP CONSTRAINT "fk_coupon_products_products_product_id";
ALTER TABLE "coupon_categories" DROP CONSTRAINT "fk_coupon_categories_coupons_coupon_id";
ALTER TABLE "coupon_categories" DROP CONSTRAINT "fk_coupon_categories_categories_category_id";
ALTER TABLE "coupon_usages" DROP CONSTRAINT "fk_coupon_usages_coupons_coupon_id";
ALTER TABLE "coupon_usages" DROP CONSTRAINT "fk_coupon_usages_users_user_id";
ALTER TABLE "coupon_usages" DROP CONSTRAINT "fk_coupon_usages_orders_order_id";
ALTER TABLE "collections" DROP CONSTRAINT "fk_collections_users_created_by";
ALTER TABLE "collections" DROP CONSTRAINT "fk_collections_users_updated_by";
ALTER TABLE "collection_products" DROP CONSTRAINT "fk_collection_products_collections_collection_id";
ALTER TABLE "collection_products" DROP CONSTRAINT "fk_collection_products_products_product_id";
ALTER TABLE "product_bundles" DROP CONSTRAINT "fk_product_bundles_products_product_id";
ALTER TABLE "product_bundles" DROP CONSTRAINT "fk_product_bundles_users_created_by";
ALTER TABLE "product_bundles" DROP CONSTRAINT "fk_product_bundles_users_updated_by";
ALTER TABLE "product_bundle_items" DROP CONSTRAINT "fk_product_bundle_items_product_bundles_product_bundle_id";
ALTER TABLE "product_bundle_items" DROP CONSTRAINT "fk_product_bundle_items_product_variants_product_variant_id";
ALTER TABLE "homepage_sections" DROP CONSTRAINT "fk_homepage_sections_users_created_by";
ALTER TABLE "homepage_sections" DROP CONSTRAINT "fk_homepage_sections_users_updated_by";
ALTER TABLE "homepage_section_items" DROP CONSTRAINT "fk_homepage_section_items_homepage_sections_homepage_section_id";
ALTER TABLE "homepage_section_items" DROP CONSTRAINT "fk_homepage_section_items_products_product_id";
ALTER TABLE "homepage_section_items" DROP CONSTRAINT "fk_homepage_section_items_categories_category_id";
ALTER TABLE "homepage_section_items" DROP CONSTRAINT "fk_homepage_section_items_brands_brand_id";
ALTER TABLE "homepage_section_items" DROP CONSTRAINT "fk_homepage_section_items_collections_collection_id";
ALTER TABLE "homepage_section_items" DROP CONSTRAINT "fk_homepage_section_items_banners_banner_id";
ALTER TABLE "banners" DROP CONSTRAINT "fk_banners_users_created_by";
ALTER TABLE "banners" DROP CONSTRAINT "fk_banners_users_updated_by";
ALTER TABLE "media_files" DROP CONSTRAINT "fk_media_files_users_uploaded_by";
ALTER TABLE "wallets" DROP CONSTRAINT "fk_wallets_users_user_id";
ALTER TABLE "wallet_transactions" DROP CONSTRAINT "fk_wallet_transactions_wallets_wallet_id";
ALTER TABLE "loyalty_accounts" DROP CONSTRAINT "fk_loyalty_accounts_users_user_id";
ALTER TABLE "loyalty_transactions" DROP CONSTRAINT "fk_loyalty_transactions_loyalty_accounts_loyalty_account_id";
ALTER TABLE "gift_cards" DROP CONSTRAINT "fk_gift_cards_users_purchased_by";
ALTER TABLE "gift_card_transactions" DROP CONSTRAINT "fk_gift_card_transactions_gift_cards_gift_card_id";
ALTER TABLE "gift_card_transactions" DROP CONSTRAINT "fk_gift_card_transactions_users_user_id";
ALTER TABLE "gift_card_transactions" DROP CONSTRAINT "fk_gift_card_transactions_orders_order_id";
ALTER TABLE "settings" DROP CONSTRAINT "fk_settings_users_updated_by";
ALTER TABLE "tax_rates" DROP CONSTRAINT "fk_tax_rates_users_created_by";
ALTER TABLE "tax_rates" DROP CONSTRAINT "fk_tax_rates_users_updated_by";
ALTER TABLE "shipping_methods" DROP CONSTRAINT "fk_shipping_methods_users_created_by";
ALTER TABLE "shipping_methods" DROP CONSTRAINT "fk_shipping_methods_users_updated_by";
ALTER TABLE "notification_templates" DROP CONSTRAINT "fk_notification_templates_users_created_by";
ALTER TABLE "notification_templates" DROP CONSTRAINT "fk_notification_templates_users_updated_by";
ALTER TABLE "notifications" DROP CONSTRAINT "fk_notifications_users_user_id";
DROP TABLE "notifications";
DROP TABLE "notification_templates";
DROP TABLE "shipping_methods";
DROP TABLE "tax_rates";
DROP TABLE "settings";
DROP TABLE "gift_card_transactions";
DROP TABLE "gift_cards";
DROP TABLE "loyalty_transactions";
DROP TABLE "loyalty_accounts";
DROP TABLE "wallet_transactions";
DROP TABLE "wallets";
DROP TABLE "media_files";
DROP TABLE "banners";
DROP TABLE "homepage_section_items";
DROP TABLE "homepage_sections";
DROP TABLE "product_bundle_items";
DROP TABLE "product_bundles";
DROP TABLE "collection_products";
DROP TABLE "collections";
DROP TABLE "coupon_usages";
DROP TABLE "coupon_categories";
DROP TABLE "coupon_products";
DROP TABLE "coupons";
DROP TABLE "refunds";
DROP TABLE "return_images";
DROP TABLE "return_items";
DROP TABLE "return_requests";
DROP TABLE "invoices";
DROP TABLE "shipment_tracking_history";
DROP TABLE "shipment_items";
DROP TABLE "shipments";
DROP TABLE "payment_transactions";
DROP TABLE "payments";
DROP TABLE "order_notes";
DROP TABLE "order_status_history";
DROP TABLE "order_addresses";
DROP TABLE "order_items";
DROP TABLE "orders";
DROP TABLE "product_review_images";
DROP TABLE "product_reviews";
DROP TABLE "product_comparisons";
DROP TABLE "recently_viewed_products";
DROP TABLE "wishlists";
DROP TABLE "cart_items";
DROP TABLE "carts";
DROP TABLE "inventory_transactions";
DROP TABLE "inventory";
DROP TABLE "product_images";
DROP TABLE "product_variant_attributes";
DROP TABLE "product_variants";
DROP TABLE "product_attributes";
DROP TABLE "product_categories";
DROP TABLE "products";
DROP TABLE "category_attributes";
DROP TABLE "attribute_values";
DROP TABLE "attributes";
DROP TABLE "brands";
DROP TABLE "categories";
DROP TABLE "user_activity_logs";
DROP TABLE "password_reset_tokens";
DROP TABLE "refresh_tokens";
DROP TABLE "user_addresses";
DROP TABLE "users";
""");

    protected override void BuildTargetModel(ModelBuilder modelBuilder) => InitialSchemaModel.Build(modelBuilder);
}
