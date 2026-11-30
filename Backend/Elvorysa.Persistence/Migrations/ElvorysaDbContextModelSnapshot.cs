using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Elvorysa.Persistence.Migrations;

[DbContext(typeof(ElvorysaDbContext))]
public sealed class ElvorysaDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder b) => ProductReturnWindowSchemaModel.Build(b);
}

// Frozen initial model; do not alter when adding later migrations.
internal static class InitialSchemaModel
{
    internal static void Build(ModelBuilder b)
    {
        b.HasAnnotation("ProductVersion", "10.0.0").HasAnnotation("Relational:MaxIdentifierLength", 63);
        NpgsqlModelBuilderExtensions.UseIdentityByDefaultColumns(b);
        b.Entity("Elvorysa.Domain.Identity.User", e =>
        {
            e.ToTable("users", tb =>
            {
                tb.HasCheckConstraint("ck_users_1", "role IN (1,2,3)");
                tb.HasCheckConstraint("ck_users_2", "access_failed_count >= 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<string>("FirstName").HasColumnName("first_name").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("LastName").HasColumnName("last_name").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("Email").HasColumnName("email").HasColumnType("character varying(254)").IsRequired().HasMaxLength(254);
            e.Property<string>("NormalizedEmail").HasColumnName("normalized_email").HasColumnType("character varying(254)").IsRequired().HasMaxLength(254);
            e.Property<string>("Mobile").HasColumnName("mobile").HasColumnType("character varying(20)").HasMaxLength(20);
            e.Property<string>("PasswordHash").HasColumnName("password_hash").HasColumnType("character varying(512)").IsRequired().HasMaxLength(512);
            e.Property<int>("Role").HasColumnName("role").HasColumnType("integer").IsRequired().HasDefaultValueSql("3");
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.Property<bool>("EmailVerified").HasColumnName("email_verified").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<bool>("MobileVerified").HasColumnName("mobile_verified").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<DateTimeOffset?>("LastLoginAt").HasColumnName("last_login_at").HasColumnType("timestamp with time zone");
            e.Property<DateTimeOffset?>("LockoutEnd").HasColumnName("lockout_end").HasColumnType("timestamp with time zone");
            e.Property<int>("AccessFailedCount").HasColumnName("access_failed_count").HasColumnType("integer").IsRequired().HasDefaultValueSql("0");
            e.Property<bool>("TwoFactorEnabled").HasColumnName("two_factor_enabled").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.HasKey("Id").HasName("pk_users");
            e.HasIndex(new[] { "NormalizedEmail" }, "ux_users_normalized_email").HasDatabaseName("ux_users_normalized_email").IsUnique();
            e.HasIndex(new[] { "Mobile" }, "ix_users_mobile").HasDatabaseName("ix_users_mobile");
        });

        b.Entity("Elvorysa.Domain.Identity.UserAddress", e =>
        {
            e.ToTable("user_addresses", tb =>
            {
                tb.HasCheckConstraint("ck_user_addresses_1", "type IN ('Shipping','Billing','Other')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("UserId").HasColumnName("user_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Type").HasColumnName("type").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.Property<string>("FullName").HasColumnName("full_name").HasColumnType("character varying(160)").IsRequired().HasMaxLength(160);
            e.Property<string>("Mobile").HasColumnName("mobile").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.Property<string>("AddressLine1").HasColumnName("address_line1").HasColumnType("character varying(250)").IsRequired().HasMaxLength(250);
            e.Property<string>("AddressLine2").HasColumnName("address_line2").HasColumnType("character varying(250)").HasMaxLength(250);
            e.Property<string>("City").HasColumnName("city").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("State").HasColumnName("state").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("Country").HasColumnName("country").HasColumnType("character varying(2)").IsRequired().HasMaxLength(2).HasDefaultValueSql("'IN'");
            e.Property<string>("PostalCode").HasColumnName("postal_code").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.Property<bool>("IsDefault").HasColumnName("is_default").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.HasKey("Id").HasName("pk_user_addresses");
            e.HasIndex(new[] { "UserId", "Type" }, "ux_user_addresses_user_id_type_filtered_1").HasDatabaseName("ux_user_addresses_user_id_type_filtered_1").IsUnique().HasFilter("is_default AND NOT is_deleted");
            e.HasIndex(new[] { "UserId" }, "ix_user_addresses_user_id").HasDatabaseName("ix_user_addresses_user_id");
        });

        b.Entity("Elvorysa.Domain.Identity.RefreshToken", e =>
        {
            e.ToTable("refresh_tokens");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid>("UserId").HasColumnName("user_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("TokenHash").HasColumnName("token_hash").HasColumnType("character varying(128)").IsRequired().HasMaxLength(128);
            e.Property<DateTimeOffset>("ExpiresAt").HasColumnName("expires_at").HasColumnType("timestamp with time zone").IsRequired();
            e.Property<DateTimeOffset?>("RevokedAt").HasColumnName("revoked_at").HasColumnType("timestamp with time zone");
            e.Property<Guid?>("ReplacedByTokenId").HasColumnName("replaced_by_token_id").HasColumnType("uuid");
            e.Property<string>("CreatedIp").HasColumnName("created_ip").HasColumnType("character varying(64)").HasMaxLength(64);
            e.Property<string>("RevokedIp").HasColumnName("revoked_ip").HasColumnType("character varying(64)").HasMaxLength(64);
            e.HasKey("Id").HasName("pk_refresh_tokens");
            e.HasIndex(new[] { "TokenHash" }, "ux_refresh_tokens_token_hash").HasDatabaseName("ux_refresh_tokens_token_hash").IsUnique();
            e.HasIndex(new[] { "ExpiresAt" }, "ix_refresh_tokens_expires_at").HasDatabaseName("ix_refresh_tokens_expires_at");
            e.HasIndex(new[] { "UserId" }, "ix_refresh_tokens_user_id").HasDatabaseName("ix_refresh_tokens_user_id");
            e.HasIndex(new[] { "ReplacedByTokenId" }, "ix_refresh_tokens_replaced_by_token_id").HasDatabaseName("ix_refresh_tokens_replaced_by_token_id");
        });

        b.Entity("Elvorysa.Domain.Identity.PasswordResetToken", e =>
        {
            e.ToTable("password_reset_tokens");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid>("UserId").HasColumnName("user_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("TokenHash").HasColumnName("token_hash").HasColumnType("character varying(128)").IsRequired().HasMaxLength(128);
            e.Property<DateTimeOffset>("ExpiresAt").HasColumnName("expires_at").HasColumnType("timestamp with time zone").IsRequired();
            e.Property<DateTimeOffset?>("UsedAt").HasColumnName("used_at").HasColumnType("timestamp with time zone");
            e.HasKey("Id").HasName("pk_password_reset_tokens");
            e.HasIndex(new[] { "TokenHash" }, "ux_password_reset_tokens_token_hash").HasDatabaseName("ux_password_reset_tokens_token_hash").IsUnique();
            e.HasIndex(new[] { "ExpiresAt" }, "ix_password_reset_tokens_expires_at").HasDatabaseName("ix_password_reset_tokens_expires_at");
            e.HasIndex(new[] { "UserId" }, "ix_password_reset_tokens_user_id").HasDatabaseName("ix_password_reset_tokens_user_id");
        });

        b.Entity("Elvorysa.Domain.Identity.UserActivityLog", e =>
        {
            e.ToTable("user_activity_logs");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid?>("UserId").HasColumnName("user_id").HasColumnType("uuid");
            e.Property<string>("Action").HasColumnName("action").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("EntityName").HasColumnName("entity_name").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<Guid?>("EntityId").HasColumnName("entity_id").HasColumnType("uuid");
            e.Property<string>("OldValues").HasColumnName("old_values").HasColumnType("jsonb");
            e.Property<string>("NewValues").HasColumnName("new_values").HasColumnType("jsonb");
            e.Property<string>("IpAddress").HasColumnName("ip_address").HasColumnType("character varying(64)").HasMaxLength(64);
            e.HasKey("Id").HasName("pk_user_activity_logs");
            e.HasIndex(new[] { "EntityName", "EntityId" }, "ix_user_activity_logs_entity_name_entity_id").HasDatabaseName("ix_user_activity_logs_entity_name_entity_id");
            e.HasIndex(new[] { "CreatedAt" }, "ix_user_activity_logs_created_at").HasDatabaseName("ix_user_activity_logs_created_at");
            e.HasIndex(new[] { "UserId" }, "ix_user_activity_logs_user_id").HasDatabaseName("ix_user_activity_logs_user_id");
        });

        b.Entity("Elvorysa.Domain.Catalog.Category", e =>
        {
            e.ToTable("categories", tb =>
            {
                tb.HasCheckConstraint("ck_categories_1", "parent_id IS NULL OR parent_id <> id");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<Guid?>("ParentId").HasColumnName("parent_id").HasColumnType("uuid");
            e.Property<string>("Name").HasColumnName("name").HasColumnType("character varying(160)").IsRequired().HasMaxLength(160);
            e.Property<string>("Slug").HasColumnName("slug").HasColumnType("character varying(180)").IsRequired().HasMaxLength(180);
            e.Property<string>("Description").HasColumnName("description").HasColumnType("text");
            e.Property<string>("ImageUrl").HasColumnName("image_url").HasColumnType("text");
            e.Property<int>("DisplayOrder").HasColumnName("display_order").HasColumnType("integer").IsRequired().HasDefaultValueSql("0");
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_categories");
            e.HasIndex(new[] { "Slug" }, "ux_categories_slug").HasDatabaseName("ux_categories_slug").IsUnique();
            e.HasIndex(new[] { "ParentId", "DisplayOrder" }, "ix_categories_parent_id_display_order").HasDatabaseName("ix_categories_parent_id_display_order");
            e.HasIndex(new[] { "CreatedBy" }, "ix_categories_created_by").HasDatabaseName("ix_categories_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_categories_updated_by").HasDatabaseName("ix_categories_updated_by");
        });

        b.Entity("Elvorysa.Domain.Catalog.Brand", e =>
        {
            e.ToTable("brands");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<string>("Name").HasColumnName("name").HasColumnType("character varying(160)").IsRequired().HasMaxLength(160);
            e.Property<string>("Slug").HasColumnName("slug").HasColumnType("character varying(180)").IsRequired().HasMaxLength(180);
            e.Property<string>("Description").HasColumnName("description").HasColumnType("text");
            e.Property<string>("LogoUrl").HasColumnName("logo_url").HasColumnType("text");
            e.Property<bool>("IsFeatured").HasColumnName("is_featured").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_brands");
            e.HasIndex(new[] { "Slug" }, "ux_brands_slug").HasDatabaseName("ux_brands_slug").IsUnique();
            e.HasIndex(new[] { "CreatedBy" }, "ix_brands_created_by").HasDatabaseName("ix_brands_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_brands_updated_by").HasDatabaseName("ix_brands_updated_by");
        });

        b.Entity("Elvorysa.Domain.Catalog.AttributeDefinition", e =>
        {
            e.ToTable("attributes", tb =>
            {
                tb.HasCheckConstraint("ck_attributes_1", "input_type IN ('Text','Textarea','Number','Dropdown','MultiSelect','Color','Boolean','Measurement')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<string>("Name").HasColumnName("name").HasColumnType("character varying(160)").IsRequired().HasMaxLength(160);
            e.Property<string>("Code").HasColumnName("code").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("InputType").HasColumnName("input_type").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.Property<string>("Unit").HasColumnName("unit").HasColumnType("character varying(40)").HasMaxLength(40);
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_attributes");
            e.HasIndex(new[] { "Code" }, "ux_attributes_code").HasDatabaseName("ux_attributes_code").IsUnique();
            e.HasIndex(new[] { "CreatedBy" }, "ix_attributes_created_by").HasDatabaseName("ix_attributes_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_attributes_updated_by").HasDatabaseName("ix_attributes_updated_by");
        });

        b.Entity("Elvorysa.Domain.Catalog.AttributeValue", e =>
        {
            e.ToTable("attribute_values");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("AttributeId").HasColumnName("attribute_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Value").HasColumnName("value").HasColumnType("character varying(200)").IsRequired().HasMaxLength(200);
            e.Property<string>("ColorCode").HasColumnName("color_code").HasColumnType("character varying(16)").HasMaxLength(16);
            e.Property<int>("DisplayOrder").HasColumnName("display_order").HasColumnType("integer").IsRequired().HasDefaultValueSql("0");
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_attribute_values");
            e.HasAlternateKey("Id", "AttributeId").HasName("ak_attribute_values_id_attribute_id");
            e.HasIndex(new[] { "AttributeId", "Value" }, "ux_attribute_values_attribute_id_value").HasDatabaseName("ux_attribute_values_attribute_id_value").IsUnique();
        });

        b.Entity("Elvorysa.Domain.Catalog.CategoryAttribute", e =>
        {
            e.ToTable("category_attributes");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("CategoryId").HasColumnName("category_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("AttributeId").HasColumnName("attribute_id").HasColumnType("uuid").IsRequired();
            e.Property<bool>("IsRequired").HasColumnName("is_required").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<bool>("IsFilterable").HasColumnName("is_filterable").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<bool>("IsVariantAxis").HasColumnName("is_variant_axis").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<int>("DisplayOrder").HasColumnName("display_order").HasColumnType("integer").IsRequired().HasDefaultValueSql("0");
            e.HasKey("Id").HasName("pk_category_attributes");
            e.HasIndex(new[] { "CategoryId", "AttributeId" }, "ux_category_attributes_category_id_attribute_id").HasDatabaseName("ux_category_attributes_category_id_attribute_id").IsUnique();
            e.HasIndex(new[] { "AttributeId" }, "ix_category_attributes_attribute_id").HasDatabaseName("ix_category_attributes_attribute_id");
        });

        b.Entity("Elvorysa.Domain.Catalog.Product", e =>
        {
            e.ToTable("products", tb =>
            {
                tb.HasCheckConstraint("ck_products_1", "status IN (1,2,3)");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<Guid>("BrandId").HasColumnName("brand_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Name").HasColumnName("name").HasColumnType("character varying(200)").IsRequired().HasMaxLength(200);
            e.Property<string>("Slug").HasColumnName("slug").HasColumnType("character varying(220)").IsRequired().HasMaxLength(220);
            e.Property<string>("Description").HasColumnName("description").HasColumnType("text").IsRequired();
            e.Property<string>("Ingredients").HasColumnName("ingredients").HasColumnType("text");
            e.Property<string>("Benefits").HasColumnName("benefits").HasColumnType("text");
            e.Property<string>("HowToUse").HasColumnName("how_to_use").HasColumnType("text");
            e.Property<string>("Warnings").HasColumnName("warnings").HasColumnType("text");
            e.Property<int>("Status").HasColumnName("status").HasColumnType("integer").IsRequired().HasDefaultValueSql("1");
            e.Property<string>("HsnCode").HasColumnName("hsn_code").HasColumnType("character varying(20)").HasMaxLength(20);
            e.Property<Guid?>("TaxRateId").HasColumnName("tax_rate_id").HasColumnType("uuid");
            e.Property<string>("MetaTitle").HasColumnName("meta_title").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property<string>("MetaDescription").HasColumnName("meta_description").HasColumnType("character varying(500)").HasMaxLength(500);
            e.HasKey("Id").HasName("pk_products");
            e.HasIndex(new[] { "Slug" }, "ux_products_slug").HasDatabaseName("ux_products_slug").IsUnique();
            e.HasIndex(new[] { "Status", "BrandId" }, "ix_products_status_brand_id").HasDatabaseName("ix_products_status_brand_id");
            e.HasIndex(new[] { "BrandId" }, "ix_products_brand_id").HasDatabaseName("ix_products_brand_id");
            e.HasIndex(new[] { "TaxRateId" }, "ix_products_tax_rate_id").HasDatabaseName("ix_products_tax_rate_id");
            e.HasIndex(new[] { "CreatedBy" }, "ix_products_created_by").HasDatabaseName("ix_products_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_products_updated_by").HasDatabaseName("ix_products_updated_by");
        });

        b.Entity("Elvorysa.Domain.Catalog.ProductCategory", e =>
        {
            e.ToTable("product_categories");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("ProductId").HasColumnName("product_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("CategoryId").HasColumnName("category_id").HasColumnType("uuid").IsRequired();
            e.Property<bool>("IsPrimary").HasColumnName("is_primary").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.HasKey("Id").HasName("pk_product_categories");
            e.HasIndex(new[] { "ProductId", "CategoryId" }, "ux_product_categories_product_id_category_id").HasDatabaseName("ux_product_categories_product_id_category_id").IsUnique();
            e.HasIndex(new[] { "ProductId" }, "ux_product_categories_product_id_filtered_2").HasDatabaseName("ux_product_categories_product_id_filtered_2").IsUnique().HasFilter("is_primary AND NOT is_deleted");
            e.HasIndex(new[] { "CategoryId" }, "ix_product_categories_category_id").HasDatabaseName("ix_product_categories_category_id");
        });

        b.Entity("Elvorysa.Domain.Catalog.ProductAttribute", e =>
        {
            e.ToTable("product_attributes", tb =>
            {
                tb.HasCheckConstraint("ck_product_attributes_1", "num_nonnulls(attribute_value_id,text_value,number_value,boolean_value) = 1");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("ProductId").HasColumnName("product_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("AttributeId").HasColumnName("attribute_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid?>("AttributeValueId").HasColumnName("attribute_value_id").HasColumnType("uuid");
            e.Property<string>("TextValue").HasColumnName("text_value").HasColumnType("text");
            e.Property<decimal?>("NumberValue").HasColumnName("number_value").HasColumnType("numeric(18,4)").HasPrecision(18,4);
            e.Property<bool?>("BooleanValue").HasColumnName("boolean_value").HasColumnType("boolean");
            e.HasKey("Id").HasName("pk_product_attributes");
            e.HasIndex(new[] { "ProductId", "AttributeId", "AttributeValueId" }, "ux_product_attributes_product_id_attribute_id_attribut_d4581116").HasDatabaseName("ux_product_attributes_product_id_attribute_id_attribut_d4581116").IsUnique().HasFilter("attribute_value_id IS NOT NULL AND NOT is_deleted");
            e.HasIndex(new[] { "ProductId", "AttributeId" }, "ux_product_attributes_product_id_attribute_id_filtered_2").HasDatabaseName("ux_product_attributes_product_id_attribute_id_filtered_2").IsUnique().HasFilter("attribute_value_id IS NULL AND NOT is_deleted");
            e.HasIndex(new[] { "ProductId" }, "ix_product_attributes_product_id").HasDatabaseName("ix_product_attributes_product_id");
            e.HasIndex(new[] { "AttributeId" }, "ix_product_attributes_attribute_id").HasDatabaseName("ix_product_attributes_attribute_id");
            e.HasIndex(new[] { "AttributeValueId" }, "ix_product_attributes_attribute_value_id").HasDatabaseName("ix_product_attributes_attribute_value_id");
            e.HasIndex(new[] { "AttributeValueId", "AttributeId" }, "ix_product_attributes_attribute_value_id_attribute_id").HasDatabaseName("ix_product_attributes_attribute_value_id_attribute_id");
        });

        b.Entity("Elvorysa.Domain.Catalog.ProductVariant", e =>
        {
            e.ToTable("product_variants", tb =>
            {
                tb.HasCheckConstraint("ck_product_variants_1", "mrp > 0 AND selling_price >= 0 AND selling_price <= mrp AND cost_price >= 0");
                tb.HasCheckConstraint("ck_product_variants_2", "(weight_grams IS NULL OR weight_grams >= 0) AND (length_cm IS NULL OR length_cm >= 0) AND (width_cm IS NULL OR width_cm >= 0) AND (height_cm IS NULL OR height_cm >= 0)");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<Guid>("ProductId").HasColumnName("product_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Sku").HasColumnName("sku").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("Barcode").HasColumnName("barcode").HasColumnType("character varying(100)").HasMaxLength(100);
            e.Property<string>("CombinationKey").HasColumnName("combination_key").HasColumnType("character varying(500)").IsRequired().HasMaxLength(500);
            e.Property<decimal>("Mrp").HasColumnName("mrp").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<decimal>("SellingPrice").HasColumnName("selling_price").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<decimal>("CostPrice").HasColumnName("cost_price").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<decimal?>("WeightGrams").HasColumnName("weight_grams").HasColumnType("numeric(18,4)").HasPrecision(18,4);
            e.Property<decimal?>("LengthCm").HasColumnName("length_cm").HasColumnType("numeric(18,4)").HasPrecision(18,4);
            e.Property<decimal?>("WidthCm").HasColumnName("width_cm").HasColumnType("numeric(18,4)").HasPrecision(18,4);
            e.Property<decimal?>("HeightCm").HasColumnName("height_cm").HasColumnType("numeric(18,4)").HasPrecision(18,4);
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_product_variants");
            e.HasAlternateKey("Id", "ProductId").HasName("ak_product_variants_id_product_id");
            e.HasIndex(new[] { "Sku" }, "ux_product_variants_sku").HasDatabaseName("ux_product_variants_sku").IsUnique();
            e.HasIndex(new[] { "Barcode" }, "ux_product_variants_barcode_filtered_2").HasDatabaseName("ux_product_variants_barcode_filtered_2").IsUnique().HasFilter("barcode IS NOT NULL");
            e.HasIndex(new[] { "ProductId", "CombinationKey" }, "ux_product_variants_product_id_combination_key").HasDatabaseName("ux_product_variants_product_id_combination_key").IsUnique();
            e.HasIndex(new[] { "CreatedBy" }, "ix_product_variants_created_by").HasDatabaseName("ix_product_variants_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_product_variants_updated_by").HasDatabaseName("ix_product_variants_updated_by");
        });

        b.Entity("Elvorysa.Domain.Catalog.ProductVariantAttribute", e =>
        {
            e.ToTable("product_variant_attributes");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("ProductVariantId").HasColumnName("product_variant_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("AttributeId").HasColumnName("attribute_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("AttributeValueId").HasColumnName("attribute_value_id").HasColumnType("uuid").IsRequired();
            e.HasKey("Id").HasName("pk_product_variant_attributes");
            e.HasIndex(new[] { "ProductVariantId", "AttributeId" }, "ux_product_variant_attributes_product_variant_id_attribute_id").HasDatabaseName("ux_product_variant_attributes_product_variant_id_attribute_id").IsUnique();
            e.HasIndex(new[] { "AttributeId" }, "ix_product_variant_attributes_attribute_id").HasDatabaseName("ix_product_variant_attributes_attribute_id");
            e.HasIndex(new[] { "AttributeValueId" }, "ix_product_variant_attributes_attribute_value_id").HasDatabaseName("ix_product_variant_attributes_attribute_value_id");
            e.HasIndex(new[] { "AttributeValueId", "AttributeId" }, "ix_product_variant_attributes_attribute_value_id_attribute_id").HasDatabaseName("ix_product_variant_attributes_attribute_value_id_attribute_id");
        });

        b.Entity("Elvorysa.Domain.Catalog.ProductImage", e =>
        {
            e.ToTable("product_images");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("ProductId").HasColumnName("product_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid?>("ProductVariantId").HasColumnName("product_variant_id").HasColumnType("uuid");
            e.Property<string>("ImageUrl").HasColumnName("image_url").HasColumnType("text").IsRequired();
            e.Property<string>("AltText").HasColumnName("alt_text").HasColumnType("character varying(250)").HasMaxLength(250);
            e.Property<bool>("IsPrimary").HasColumnName("is_primary").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<int>("DisplayOrder").HasColumnName("display_order").HasColumnType("integer").IsRequired().HasDefaultValueSql("0");
            e.HasKey("Id").HasName("pk_product_images");
            e.HasIndex(new[] { "ProductId", "DisplayOrder" }, "ix_product_images_product_id_display_order").HasDatabaseName("ix_product_images_product_id_display_order");
            e.HasIndex(new[] { "ProductId" }, "ux_product_images_product_id_filtered_2").HasDatabaseName("ux_product_images_product_id_filtered_2").IsUnique().HasFilter("product_variant_id IS NULL AND is_primary AND NOT is_deleted");
            e.HasIndex(new[] { "ProductVariantId" }, "ux_product_images_product_variant_id_filtered_3").HasDatabaseName("ux_product_images_product_variant_id_filtered_3").IsUnique().HasFilter("product_variant_id IS NOT NULL AND is_primary AND NOT is_deleted");
            e.HasIndex(new[] { "ProductVariantId" }, "ix_product_images_product_variant_id").HasDatabaseName("ix_product_images_product_variant_id");
            e.HasIndex(new[] { "ProductVariantId", "ProductId" }, "ix_product_images_product_variant_id_product_id").HasDatabaseName("ix_product_images_product_variant_id_product_id");
        });

        b.Entity("Elvorysa.Domain.Catalog.Inventory", e =>
        {
            e.ToTable("inventory", tb =>
            {
                tb.HasCheckConstraint("ck_inventory_1", "quantity >= 0 AND reserved_quantity >= 0 AND reserved_quantity <= quantity AND low_stock_threshold >= 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("ProductVariantId").HasColumnName("product_variant_id").HasColumnType("uuid").IsRequired();
            e.Property<int>("Quantity").HasColumnName("quantity").HasColumnType("integer").IsRequired().HasDefaultValueSql("0");
            e.Property<int>("ReservedQuantity").HasColumnName("reserved_quantity").HasColumnType("integer").IsRequired().HasDefaultValueSql("0");
            e.Property<int>("AvailableQuantity").HasColumnName("available_quantity").HasColumnType("integer").IsRequired().HasComputedColumnSql("quantity - reserved_quantity", stored: true);
            e.Property<int>("LowStockThreshold").HasColumnName("low_stock_threshold").HasColumnType("integer").IsRequired().HasDefaultValueSql("5");
            e.HasKey("Id").HasName("pk_inventory");
            e.HasIndex(new[] { "ProductVariantId" }, "ux_inventory_product_variant_id").HasDatabaseName("ux_inventory_product_variant_id").IsUnique();
        });

        b.Entity("Elvorysa.Domain.Inventory.InventoryTransaction", e =>
        {
            e.ToTable("inventory_transactions", tb =>
            {
                tb.HasCheckConstraint("ck_inventory_transactions_1", "type IN ('Opening','Reserve','Release','Dispatch','Return','Damage','Adjustment')");
                tb.HasCheckConstraint("ck_inventory_transactions_2", "previous_quantity >= 0 AND new_quantity >= 0 AND previous_reserved_quantity BETWEEN 0 AND previous_quantity AND new_reserved_quantity BETWEEN 0 AND new_quantity");
                tb.HasCheckConstraint("ck_inventory_transactions_3", "new_quantity = previous_quantity + quantity_change AND new_reserved_quantity = previous_reserved_quantity + reserved_quantity_change");
                tb.HasCheckConstraint("ck_inventory_transactions_4", "quantity_change <> 0 OR reserved_quantity_change <> 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("ProductVariantId").HasColumnName("product_variant_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Type").HasColumnName("type").HasColumnType("character varying(25)").IsRequired().HasMaxLength(25);
            e.Property<int>("QuantityChange").HasColumnName("quantity_change").HasColumnType("integer").IsRequired();
            e.Property<int>("ReservedQuantityChange").HasColumnName("reserved_quantity_change").HasColumnType("integer").IsRequired();
            e.Property<int>("PreviousQuantity").HasColumnName("previous_quantity").HasColumnType("integer").IsRequired();
            e.Property<int>("NewQuantity").HasColumnName("new_quantity").HasColumnType("integer").IsRequired();
            e.Property<int>("PreviousReservedQuantity").HasColumnName("previous_reserved_quantity").HasColumnType("integer").IsRequired();
            e.Property<int>("NewReservedQuantity").HasColumnName("new_reserved_quantity").HasColumnType("integer").IsRequired();
            e.Property<string>("ReferenceType").HasColumnName("reference_type").HasColumnType("character varying(50)").HasMaxLength(50);
            e.Property<Guid?>("ReferenceId").HasColumnName("reference_id").HasColumnType("uuid");
            e.Property<string>("Remarks").HasColumnName("remarks").HasColumnType("text");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.HasKey("Id").HasName("pk_inventory_transactions");
            e.HasIndex(new[] { "ProductVariantId", "CreatedAt" }, "ix_inventory_transactions_product_variant_id_created_at").HasDatabaseName("ix_inventory_transactions_product_variant_id_created_at");
            e.HasIndex(new[] { "ReferenceType", "ReferenceId" }, "ix_inventory_transactions_reference_type_reference_id").HasDatabaseName("ix_inventory_transactions_reference_type_reference_id");
            e.HasIndex(new[] { "CreatedBy" }, "ix_inventory_transactions_created_by").HasDatabaseName("ix_inventory_transactions_created_by");
        });

        b.Entity("Elvorysa.Domain.Shopping.Cart", e =>
        {
            e.ToTable("carts", tb =>
            {
                tb.HasCheckConstraint("ck_carts_1", "user_id IS NOT NULL OR session_id IS NOT NULL");
                tb.HasCheckConstraint("ck_carts_2", "status IN ('Active','Converted','Abandoned','Expired')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid?>("UserId").HasColumnName("user_id").HasColumnType("uuid");
            e.Property<string>("SessionId").HasColumnName("session_id").HasColumnType("character varying(128)").HasMaxLength(128);
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20).HasDefaultValueSql("'Active'");
            e.Property<Guid?>("CouponId").HasColumnName("coupon_id").HasColumnType("uuid");
            e.Property<DateTimeOffset?>("ExpiresAt").HasColumnName("expires_at").HasColumnType("timestamp with time zone");
            e.HasKey("Id").HasName("pk_carts");
            e.HasIndex(new[] { "UserId" }, "ux_carts_user_id_filtered_1").HasDatabaseName("ux_carts_user_id_filtered_1").IsUnique().HasFilter("user_id IS NOT NULL AND status = 'Active'");
            e.HasIndex(new[] { "SessionId" }, "ux_carts_session_id_filtered_2").HasDatabaseName("ux_carts_session_id_filtered_2").IsUnique().HasFilter("session_id IS NOT NULL AND status = 'Active'");
            e.HasIndex(new[] { "UserId" }, "ix_carts_user_id").HasDatabaseName("ix_carts_user_id");
            e.HasIndex(new[] { "CouponId" }, "ix_carts_coupon_id").HasDatabaseName("ix_carts_coupon_id");
        });

        b.Entity("Elvorysa.Domain.Shopping.CartItem", e =>
        {
            e.ToTable("cart_items", tb =>
            {
                tb.HasCheckConstraint("ck_cart_items_1", "quantity > 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid>("CartId").HasColumnName("cart_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("ProductVariantId").HasColumnName("product_variant_id").HasColumnType("uuid").IsRequired();
            e.Property<int>("Quantity").HasColumnName("quantity").HasColumnType("integer").IsRequired();
            e.HasKey("Id").HasName("pk_cart_items");
            e.HasIndex(new[] { "CartId", "ProductVariantId" }, "ux_cart_items_cart_id_product_variant_id").HasDatabaseName("ux_cart_items_cart_id_product_variant_id").IsUnique();
            e.HasIndex(new[] { "ProductVariantId" }, "ix_cart_items_product_variant_id").HasDatabaseName("ix_cart_items_product_variant_id");
        });

        b.Entity("Elvorysa.Domain.Shopping.Wishlist", e =>
        {
            e.ToTable("wishlists");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("UserId").HasColumnName("user_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("ProductId").HasColumnName("product_id").HasColumnType("uuid").IsRequired();
            e.HasKey("Id").HasName("pk_wishlists");
            e.HasIndex(new[] { "UserId", "ProductId" }, "ux_wishlists_user_id_product_id").HasDatabaseName("ux_wishlists_user_id_product_id").IsUnique();
            e.HasIndex(new[] { "ProductId" }, "ix_wishlists_product_id").HasDatabaseName("ix_wishlists_product_id");
        });

        b.Entity("Elvorysa.Domain.Shopping.RecentlyViewedProduct", e =>
        {
            e.ToTable("recently_viewed_products");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid>("UserId").HasColumnName("user_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("ProductId").HasColumnName("product_id").HasColumnType("uuid").IsRequired();
            e.Property<DateTimeOffset>("ViewedAt").HasColumnName("viewed_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.HasKey("Id").HasName("pk_recently_viewed_products");
            e.HasIndex(new[] { "UserId", "ProductId" }, "ux_recently_viewed_products_user_id_product_id").HasDatabaseName("ux_recently_viewed_products_user_id_product_id").IsUnique();
            e.HasIndex(new[] { "UserId", "ViewedAt" }, "ix_recently_viewed_products_user_id_viewed_at").HasDatabaseName("ix_recently_viewed_products_user_id_viewed_at");
            e.HasIndex(new[] { "ProductId" }, "ix_recently_viewed_products_product_id").HasDatabaseName("ix_recently_viewed_products_product_id");
        });

        b.Entity("Elvorysa.Domain.Shopping.ProductComparison", e =>
        {
            e.ToTable("product_comparisons");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("UserId").HasColumnName("user_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("ProductId").HasColumnName("product_id").HasColumnType("uuid").IsRequired();
            e.HasKey("Id").HasName("pk_product_comparisons");
            e.HasIndex(new[] { "UserId", "ProductId" }, "ux_product_comparisons_user_id_product_id").HasDatabaseName("ux_product_comparisons_user_id_product_id").IsUnique();
            e.HasIndex(new[] { "ProductId" }, "ix_product_comparisons_product_id").HasDatabaseName("ix_product_comparisons_product_id");
        });

        b.Entity("Elvorysa.Domain.Shopping.ProductReview", e =>
        {
            e.ToTable("product_reviews", tb =>
            {
                tb.HasCheckConstraint("ck_product_reviews_1", "rating BETWEEN 1 AND 5");
                tb.HasCheckConstraint("ck_product_reviews_2", "status IN ('Pending','Approved','Rejected')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("UserId").HasColumnName("user_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("ProductId").HasColumnName("product_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid?>("OrderItemId").HasColumnName("order_item_id").HasColumnType("uuid");
            e.Property<int>("Rating").HasColumnName("rating").HasColumnType("integer").IsRequired();
            e.Property<string>("Title").HasColumnName("title").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property<string>("Comment").HasColumnName("comment").HasColumnType("text");
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20).HasDefaultValueSql("'Pending'");
            e.HasKey("Id").HasName("pk_product_reviews");
            e.HasIndex(new[] { "UserId", "ProductId" }, "ux_product_reviews_user_id_product_id").HasDatabaseName("ux_product_reviews_user_id_product_id").IsUnique();
            e.HasIndex(new[] { "ProductId", "Status" }, "ix_product_reviews_product_id_status").HasDatabaseName("ix_product_reviews_product_id_status");
            e.HasIndex(new[] { "OrderItemId" }, "ix_product_reviews_order_item_id").HasDatabaseName("ix_product_reviews_order_item_id");
        });

        b.Entity("Elvorysa.Domain.Shopping.ProductReviewImage", e =>
        {
            e.ToTable("product_review_images");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("ProductReviewId").HasColumnName("product_review_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("ImageUrl").HasColumnName("image_url").HasColumnType("text").IsRequired();
            e.HasKey("Id").HasName("pk_product_review_images");
            e.HasIndex(new[] { "ProductReviewId" }, "ix_product_review_images_product_review_id").HasDatabaseName("ix_product_review_images_product_review_id");
        });

        b.Entity("Elvorysa.Domain.Orders.Order", e =>
        {
            e.ToTable("orders", tb =>
            {
                tb.HasCheckConstraint("ck_orders_1", "order_status IN ('Pending','Confirmed','Processing','Packed','Shipped','OutForDelivery','Delivered','Cancelled','PartiallyReturned','Returned')");
                tb.HasCheckConstraint("ck_orders_2", "payment_status IN ('Pending','Authorized','Paid','Failed','PartiallyRefunded','Refunded')");
                tb.HasCheckConstraint("ck_orders_3", "subtotal >= 0 AND discount >= 0 AND tax >= 0 AND shipping >= 0 AND wallet >= 0 AND loyalty >= 0 AND gift_card_amount >= 0 AND grand_total >= 0");
                tb.HasCheckConstraint("ck_orders_4", "grand_total = subtotal - discount + tax + shipping - wallet - loyalty - gift_card_amount");
                tb.HasCheckConstraint("ck_orders_5", "currency = 'INR'");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<string>("OrderNumber").HasColumnName("order_number").HasColumnType("character varying(50)").IsRequired().HasMaxLength(50);
            e.Property<Guid?>("UserId").HasColumnName("user_id").HasColumnType("uuid");
            e.Property<string>("OrderStatus").HasColumnName("order_status").HasColumnType("character varying(30)").IsRequired().HasMaxLength(30).HasDefaultValueSql("'Pending'");
            e.Property<string>("PaymentStatus").HasColumnName("payment_status").HasColumnType("character varying(25)").IsRequired().HasMaxLength(25).HasDefaultValueSql("'Pending'");
            e.Property<decimal>("Subtotal").HasColumnName("subtotal").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<decimal>("Discount").HasColumnName("discount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2).HasDefaultValueSql("0");
            e.Property<decimal>("Tax").HasColumnName("tax").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2).HasDefaultValueSql("0");
            e.Property<decimal>("Shipping").HasColumnName("shipping").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2).HasDefaultValueSql("0");
            e.Property<decimal>("Wallet").HasColumnName("wallet").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2).HasDefaultValueSql("0");
            e.Property<decimal>("Loyalty").HasColumnName("loyalty").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2).HasDefaultValueSql("0");
            e.Property<decimal>("GiftCardAmount").HasColumnName("gift_card_amount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2).HasDefaultValueSql("0");
            e.Property<decimal>("GrandTotal").HasColumnName("grand_total").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<string>("CouponCode").HasColumnName("coupon_code").HasColumnType("character varying(100)").HasMaxLength(100);
            e.Property<DateTimeOffset>("PlacedAt").HasColumnName("placed_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<string>("Currency").HasColumnName("currency").HasColumnType("character varying(3)").IsRequired().HasMaxLength(3).HasDefaultValueSql("'INR'");
            e.HasKey("Id").HasName("pk_orders");
            e.HasIndex(new[] { "OrderNumber" }, "ux_orders_order_number").HasDatabaseName("ux_orders_order_number").IsUnique();
            e.HasIndex(new[] { "UserId", "PlacedAt" }, "ix_orders_user_id_placed_at").HasDatabaseName("ix_orders_user_id_placed_at");
            e.HasIndex(new[] { "OrderStatus", "PlacedAt" }, "ix_orders_order_status_placed_at").HasDatabaseName("ix_orders_order_status_placed_at");
        });

        b.Entity("Elvorysa.Domain.Orders.OrderItem", e =>
        {
            e.ToTable("order_items", tb =>
            {
                tb.HasCheckConstraint("ck_order_items_1", "quantity > 0 AND unit_price >= 0 AND discount >= 0 AND tax_rate BETWEEN 0 AND 100 AND tax_amount >= 0 AND total >= 0");
                tb.HasCheckConstraint("ck_order_items_2", "total = quantity * unit_price - discount + tax_amount");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("OrderId").HasColumnName("order_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("ProductVariantId").HasColumnName("product_variant_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("ProductName").HasColumnName("product_name").HasColumnType("character varying(200)").IsRequired().HasMaxLength(200);
            e.Property<string>("BrandName").HasColumnName("brand_name").HasColumnType("character varying(160)").IsRequired().HasMaxLength(160);
            e.Property<string>("VariantName").HasColumnName("variant_name").HasColumnType("character varying(250)").HasMaxLength(250);
            e.Property<string>("Sku").HasColumnName("sku").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<int>("Quantity").HasColumnName("quantity").HasColumnType("integer").IsRequired();
            e.Property<decimal>("UnitPrice").HasColumnName("unit_price").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<decimal>("Discount").HasColumnName("discount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2).HasDefaultValueSql("0");
            e.Property<decimal>("TaxRate").HasColumnName("tax_rate").HasColumnType("numeric(18,4)").IsRequired().HasPrecision(18,4).HasDefaultValueSql("0");
            e.Property<decimal>("TaxAmount").HasColumnName("tax_amount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2).HasDefaultValueSql("0");
            e.Property<decimal>("Total").HasColumnName("total").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.HasKey("Id").HasName("pk_order_items");
            e.HasIndex(new[] { "OrderId" }, "ix_order_items_order_id").HasDatabaseName("ix_order_items_order_id");
            e.HasIndex(new[] { "ProductVariantId" }, "ix_order_items_product_variant_id").HasDatabaseName("ix_order_items_product_variant_id");
        });

        b.Entity("Elvorysa.Domain.Orders.OrderAddress", e =>
        {
            e.ToTable("order_addresses", tb =>
            {
                tb.HasCheckConstraint("ck_order_addresses_1", "type IN ('Shipping','Billing')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("OrderId").HasColumnName("order_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Type").HasColumnName("type").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.Property<string>("FullName").HasColumnName("full_name").HasColumnType("character varying(160)").IsRequired().HasMaxLength(160);
            e.Property<string>("Mobile").HasColumnName("mobile").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.Property<string>("AddressLine1").HasColumnName("address_line1").HasColumnType("character varying(250)").IsRequired().HasMaxLength(250);
            e.Property<string>("AddressLine2").HasColumnName("address_line2").HasColumnType("character varying(250)").HasMaxLength(250);
            e.Property<string>("City").HasColumnName("city").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("State").HasColumnName("state").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("Country").HasColumnName("country").HasColumnType("character varying(2)").IsRequired().HasMaxLength(2).HasDefaultValueSql("'IN'");
            e.Property<string>("PostalCode").HasColumnName("postal_code").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.HasKey("Id").HasName("pk_order_addresses");
            e.HasIndex(new[] { "OrderId", "Type" }, "ux_order_addresses_order_id_type").HasDatabaseName("ux_order_addresses_order_id_type").IsUnique();
        });

        b.Entity("Elvorysa.Domain.Orders.OrderStatusHistory", e =>
        {
            e.ToTable("order_status_history");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("OrderId").HasColumnName("order_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("PreviousStatus").HasColumnName("previous_status").HasColumnType("character varying(30)").HasMaxLength(30);
            e.Property<string>("NewStatus").HasColumnName("new_status").HasColumnType("character varying(30)").IsRequired().HasMaxLength(30);
            e.Property<string>("Remarks").HasColumnName("remarks").HasColumnType("text");
            e.Property<Guid?>("ChangedBy").HasColumnName("changed_by").HasColumnType("uuid");
            e.HasKey("Id").HasName("pk_order_status_history");
            e.HasIndex(new[] { "OrderId", "CreatedAt" }, "ix_order_status_history_order_id_created_at").HasDatabaseName("ix_order_status_history_order_id_created_at");
            e.HasIndex(new[] { "ChangedBy" }, "ix_order_status_history_changed_by").HasDatabaseName("ix_order_status_history_changed_by");
        });

        b.Entity("Elvorysa.Domain.Orders.OrderNote", e =>
        {
            e.ToTable("order_notes");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("OrderId").HasColumnName("order_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid?>("UserId").HasColumnName("user_id").HasColumnType("uuid");
            e.Property<string>("Note").HasColumnName("note").HasColumnType("text").IsRequired();
            e.Property<bool>("IsInternal").HasColumnName("is_internal").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_order_notes");
            e.HasIndex(new[] { "OrderId" }, "ix_order_notes_order_id").HasDatabaseName("ix_order_notes_order_id");
            e.HasIndex(new[] { "UserId" }, "ix_order_notes_user_id").HasDatabaseName("ix_order_notes_user_id");
        });

        b.Entity("Elvorysa.Domain.Fulfillment.Payment", e =>
        {
            e.ToTable("payments", tb =>
            {
                tb.HasCheckConstraint("ck_payments_1", "amount > 0");
                tb.HasCheckConstraint("ck_payments_2", "currency = 'INR'");
                tb.HasCheckConstraint("ck_payments_3", "status IN ('Pending','Authorized','Paid','Failed','Cancelled','PartiallyRefunded','Refunded')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid>("OrderId").HasColumnName("order_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Method").HasColumnName("method").HasColumnType("character varying(30)").IsRequired().HasMaxLength(30);
            e.Property<string>("Gateway").HasColumnName("gateway").HasColumnType("character varying(60)").HasMaxLength(60);
            e.Property<decimal>("Amount").HasColumnName("amount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(25)").IsRequired().HasMaxLength(25).HasDefaultValueSql("'Pending'");
            e.Property<string>("TransactionId").HasColumnName("transaction_id").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property<string>("GatewayOrderId").HasColumnName("gateway_order_id").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property<DateTimeOffset?>("PaidAt").HasColumnName("paid_at").HasColumnType("timestamp with time zone");
            e.Property<string>("Currency").HasColumnName("currency").HasColumnType("character varying(3)").IsRequired().HasMaxLength(3).HasDefaultValueSql("'INR'");
            e.HasKey("Id").HasName("pk_payments");
            e.HasIndex(new[] { "Gateway", "TransactionId" }, "ux_payments_gateway_transaction_id_filtered_1").HasDatabaseName("ux_payments_gateway_transaction_id_filtered_1").IsUnique().HasFilter("transaction_id IS NOT NULL");
            e.HasIndex(new[] { "Gateway", "GatewayOrderId" }, "ux_payments_gateway_gateway_order_id_filtered_2").HasDatabaseName("ux_payments_gateway_gateway_order_id_filtered_2").IsUnique().HasFilter("gateway_order_id IS NOT NULL");
            e.HasIndex(new[] { "OrderId" }, "ix_payments_order_id").HasDatabaseName("ix_payments_order_id");
        });

        b.Entity("Elvorysa.Domain.Fulfillment.PaymentTransaction", e =>
        {
            e.ToTable("payment_transactions", tb =>
            {
                tb.HasCheckConstraint("ck_payment_transactions_1", "amount >= 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("PaymentId").HasColumnName("payment_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Type").HasColumnName("type").HasColumnType("character varying(30)").IsRequired().HasMaxLength(30);
            e.Property<string>("GatewayReference").HasColumnName("gateway_reference").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property<decimal>("Amount").HasColumnName("amount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(30)").IsRequired().HasMaxLength(30);
            e.Property<string>("ResponseJson").HasColumnName("response_json").HasColumnType("jsonb");
            e.HasKey("Id").HasName("pk_payment_transactions");
            e.HasIndex(new[] { "PaymentId", "Type", "GatewayReference" }, "ux_payment_transactions_payment_id_type_gateway_refere_d69371e2").HasDatabaseName("ux_payment_transactions_payment_id_type_gateway_refere_d69371e2").IsUnique().HasFilter("gateway_reference IS NOT NULL");
            e.HasIndex(new[] { "PaymentId" }, "ix_payment_transactions_payment_id").HasDatabaseName("ix_payment_transactions_payment_id");
        });

        b.Entity("Elvorysa.Domain.Fulfillment.Shipment", e =>
        {
            e.ToTable("shipments", tb =>
            {
                tb.HasCheckConstraint("ck_shipments_1", "status IN ('Pending','Packed','Shipped','InTransit','OutForDelivery','Delivered','Failed','Returned','Cancelled')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid>("OrderId").HasColumnName("order_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Courier").HasColumnName("courier").HasColumnType("character varying(100)").HasMaxLength(100);
            e.Property<string>("TrackingNumber").HasColumnName("tracking_number").HasColumnType("character varying(120)").HasMaxLength(120);
            e.Property<string>("Awb").HasColumnName("awb").HasColumnType("character varying(120)").HasMaxLength(120);
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(30)").IsRequired().HasMaxLength(30).HasDefaultValueSql("'Pending'");
            e.Property<DateTimeOffset?>("ShippedAt").HasColumnName("shipped_at").HasColumnType("timestamp with time zone");
            e.Property<DateTimeOffset?>("DeliveredAt").HasColumnName("delivered_at").HasColumnType("timestamp with time zone");
            e.HasKey("Id").HasName("pk_shipments");
            e.HasIndex(new[] { "Courier", "Awb" }, "ux_shipments_courier_awb_filtered_1").HasDatabaseName("ux_shipments_courier_awb_filtered_1").IsUnique().HasFilter("awb IS NOT NULL");
            e.HasIndex(new[] { "OrderId" }, "ix_shipments_order_id").HasDatabaseName("ix_shipments_order_id");
        });

        b.Entity("Elvorysa.Domain.Fulfillment.ShipmentItem", e =>
        {
            e.ToTable("shipment_items", tb =>
            {
                tb.HasCheckConstraint("ck_shipment_items_1", "quantity > 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("ShipmentId").HasColumnName("shipment_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("OrderItemId").HasColumnName("order_item_id").HasColumnType("uuid").IsRequired();
            e.Property<int>("Quantity").HasColumnName("quantity").HasColumnType("integer").IsRequired();
            e.HasKey("Id").HasName("pk_shipment_items");
            e.HasIndex(new[] { "ShipmentId", "OrderItemId" }, "ux_shipment_items_shipment_id_order_item_id").HasDatabaseName("ux_shipment_items_shipment_id_order_item_id").IsUnique();
            e.HasIndex(new[] { "OrderItemId" }, "ix_shipment_items_order_item_id").HasDatabaseName("ix_shipment_items_order_item_id");
        });

        b.Entity("Elvorysa.Domain.Fulfillment.ShipmentTrackingHistory", e =>
        {
            e.ToTable("shipment_tracking_history");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("ShipmentId").HasColumnName("shipment_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(50)").IsRequired().HasMaxLength(50);
            e.Property<string>("Location").HasColumnName("location").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property<string>("Description").HasColumnName("description").HasColumnType("text");
            e.Property<DateTimeOffset>("EventAt").HasColumnName("event_at").HasColumnType("timestamp with time zone").IsRequired();
            e.HasKey("Id").HasName("pk_shipment_tracking_history");
            e.HasIndex(new[] { "ShipmentId", "EventAt" }, "ix_shipment_tracking_history_shipment_id_event_at").HasDatabaseName("ix_shipment_tracking_history_shipment_id_event_at");
        });

        b.Entity("Elvorysa.Domain.Fulfillment.Invoice", e =>
        {
            e.ToTable("invoices", tb =>
            {
                tb.HasCheckConstraint("ck_invoices_1", "total >= 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("OrderId").HasColumnName("order_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("InvoiceNumber").HasColumnName("invoice_number").HasColumnType("character varying(80)").IsRequired().HasMaxLength(80);
            e.Property<DateTimeOffset>("InvoiceDate").HasColumnName("invoice_date").HasColumnType("timestamp with time zone").IsRequired();
            e.Property<string>("SellerSnapshot").HasColumnName("seller_snapshot").HasColumnType("jsonb").IsRequired();
            e.Property<string>("BuyerSnapshot").HasColumnName("buyer_snapshot").HasColumnType("jsonb").IsRequired();
            e.Property<string>("TaxBreakdownJson").HasColumnName("tax_breakdown_json").HasColumnType("jsonb").IsRequired();
            e.Property<decimal>("Total").HasColumnName("total").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<string>("PdfUrl").HasColumnName("pdf_url").HasColumnType("text");
            e.HasKey("Id").HasName("pk_invoices");
            e.HasIndex(new[] { "InvoiceNumber" }, "ux_invoices_invoice_number").HasDatabaseName("ux_invoices_invoice_number").IsUnique();
            e.HasIndex(new[] { "OrderId" }, "ix_invoices_order_id").HasDatabaseName("ix_invoices_order_id");
        });

        b.Entity("Elvorysa.Domain.Returns.ReturnRequest", e =>
        {
            e.ToTable("return_requests", tb =>
            {
                tb.HasCheckConstraint("ck_return_requests_1", "status IN ('Requested','Approved','Rejected','PickupScheduled','Received','Inspected','Completed','Cancelled')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<string>("ReturnNumber").HasColumnName("return_number").HasColumnType("character varying(50)").IsRequired().HasMaxLength(50);
            e.Property<Guid>("OrderId").HasColumnName("order_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid?>("UserId").HasColumnName("user_id").HasColumnType("uuid");
            e.Property<string>("Reason").HasColumnName("reason").HasColumnType("character varying(200)").IsRequired().HasMaxLength(200);
            e.Property<string>("Description").HasColumnName("description").HasColumnType("text");
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(25)").IsRequired().HasMaxLength(25).HasDefaultValueSql("'Requested'");
            e.Property<DateTimeOffset>("RequestedAt").HasColumnName("requested_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid?>("ApprovedBy").HasColumnName("approved_by").HasColumnType("uuid");
            e.Property<DateTimeOffset?>("ApprovedAt").HasColumnName("approved_at").HasColumnType("timestamp with time zone");
            e.HasKey("Id").HasName("pk_return_requests");
            e.HasIndex(new[] { "ReturnNumber" }, "ux_return_requests_return_number").HasDatabaseName("ux_return_requests_return_number").IsUnique();
            e.HasIndex(new[] { "Status", "RequestedAt" }, "ix_return_requests_status_requested_at").HasDatabaseName("ix_return_requests_status_requested_at");
            e.HasIndex(new[] { "OrderId" }, "ix_return_requests_order_id").HasDatabaseName("ix_return_requests_order_id");
            e.HasIndex(new[] { "UserId" }, "ix_return_requests_user_id").HasDatabaseName("ix_return_requests_user_id");
            e.HasIndex(new[] { "ApprovedBy" }, "ix_return_requests_approved_by").HasDatabaseName("ix_return_requests_approved_by");
        });

        b.Entity("Elvorysa.Domain.Returns.ReturnItem", e =>
        {
            e.ToTable("return_items", tb =>
            {
                tb.HasCheckConstraint("ck_return_items_1", "quantity > 0 AND refund_amount >= 0");
                tb.HasCheckConstraint("ck_return_items_2", "status IN ('Pending','Approved','Rejected','Received','Inspected','Completed')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid>("ReturnRequestId").HasColumnName("return_request_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("OrderItemId").HasColumnName("order_item_id").HasColumnType("uuid").IsRequired();
            e.Property<int>("Quantity").HasColumnName("quantity").HasColumnType("integer").IsRequired();
            e.Property<string>("Condition").HasColumnName("condition").HasColumnType("character varying(30)").HasMaxLength(30);
            e.Property<decimal>("RefundAmount").HasColumnName("refund_amount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2).HasDefaultValueSql("0");
            e.Property<bool>("Restock").HasColumnName("restock").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(25)").IsRequired().HasMaxLength(25).HasDefaultValueSql("'Pending'");
            e.HasKey("Id").HasName("pk_return_items");
            e.HasIndex(new[] { "ReturnRequestId", "OrderItemId" }, "ux_return_items_return_request_id_order_item_id").HasDatabaseName("ux_return_items_return_request_id_order_item_id").IsUnique();
            e.HasIndex(new[] { "OrderItemId" }, "ix_return_items_order_item_id").HasDatabaseName("ix_return_items_order_item_id");
        });

        b.Entity("Elvorysa.Domain.Returns.ReturnImage", e =>
        {
            e.ToTable("return_images");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("ReturnRequestId").HasColumnName("return_request_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("ImageUrl").HasColumnName("image_url").HasColumnType("text").IsRequired();
            e.HasKey("Id").HasName("pk_return_images");
            e.HasIndex(new[] { "ReturnRequestId" }, "ix_return_images_return_request_id").HasDatabaseName("ix_return_images_return_request_id");
        });

        b.Entity("Elvorysa.Domain.Returns.Refund", e =>
        {
            e.ToTable("refunds", tb =>
            {
                tb.HasCheckConstraint("ck_refunds_1", "amount > 0");
                tb.HasCheckConstraint("ck_refunds_2", "status IN ('Pending','Approved','Processing','Succeeded','Failed','Rejected')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid>("ReturnRequestId").HasColumnName("return_request_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid?>("PaymentId").HasColumnName("payment_id").HasColumnType("uuid");
            e.Property<string>("Method").HasColumnName("method").HasColumnType("character varying(30)").IsRequired().HasMaxLength(30);
            e.Property<decimal>("Amount").HasColumnName("amount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<string>("GatewayRefundId").HasColumnName("gateway_refund_id").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(25)").IsRequired().HasMaxLength(25).HasDefaultValueSql("'Pending'");
            e.Property<Guid?>("ApprovedBy").HasColumnName("approved_by").HasColumnType("uuid");
            e.Property<DateTimeOffset?>("RefundedAt").HasColumnName("refunded_at").HasColumnType("timestamp with time zone");
            e.HasKey("Id").HasName("pk_refunds");
            e.HasIndex(new[] { "PaymentId", "GatewayRefundId" }, "ux_refunds_payment_id_gateway_refund_id_filtered_1").HasDatabaseName("ux_refunds_payment_id_gateway_refund_id_filtered_1").IsUnique().HasFilter("gateway_refund_id IS NOT NULL");
            e.HasIndex(new[] { "ReturnRequestId" }, "ix_refunds_return_request_id").HasDatabaseName("ix_refunds_return_request_id");
            e.HasIndex(new[] { "PaymentId" }, "ix_refunds_payment_id").HasDatabaseName("ix_refunds_payment_id");
            e.HasIndex(new[] { "ApprovedBy" }, "ix_refunds_approved_by").HasDatabaseName("ix_refunds_approved_by");
        });

        b.Entity("Elvorysa.Domain.Marketing.Coupon", e =>
        {
            e.ToTable("coupons", tb =>
            {
                tb.HasCheckConstraint("ck_coupons_1", "discount_type IN ('Fixed','Percentage')");
                tb.HasCheckConstraint("ck_coupons_2", "discount_value > 0 AND min_order >= 0 AND (max_discount IS NULL OR max_discount >= 0) AND (discount_type <> 'Percentage' OR discount_value <= 100)");
                tb.HasCheckConstraint("ck_coupons_3", "(usage_limit IS NULL OR usage_limit > 0) AND (per_user_limit IS NULL OR per_user_limit > 0)");
                tb.HasCheckConstraint("ck_coupons_4", "starts_at IS NULL OR expires_at IS NULL OR expires_at > starts_at");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<string>("Code").HasColumnName("code").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("DiscountType").HasColumnName("discount_type").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.Property<decimal>("DiscountValue").HasColumnName("discount_value").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<decimal>("MinOrder").HasColumnName("min_order").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2).HasDefaultValueSql("0");
            e.Property<decimal?>("MaxDiscount").HasColumnName("max_discount").HasColumnType("numeric(18,2)").HasPrecision(18,2);
            e.Property<int?>("UsageLimit").HasColumnName("usage_limit").HasColumnType("integer");
            e.Property<int?>("PerUserLimit").HasColumnName("per_user_limit").HasColumnType("integer");
            e.Property<DateTimeOffset?>("StartsAt").HasColumnName("starts_at").HasColumnType("timestamp with time zone");
            e.Property<DateTimeOffset?>("ExpiresAt").HasColumnName("expires_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_coupons");
            e.HasIndex(new[] { "Code" }, "ux_coupons_code").HasDatabaseName("ux_coupons_code").IsUnique();
            e.HasIndex(new[] { "CreatedBy" }, "ix_coupons_created_by").HasDatabaseName("ix_coupons_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_coupons_updated_by").HasDatabaseName("ix_coupons_updated_by");
        });

        b.Entity("Elvorysa.Domain.Marketing.CouponProduct", e =>
        {
            e.ToTable("coupon_products");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("CouponId").HasColumnName("coupon_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("ProductId").HasColumnName("product_id").HasColumnType("uuid").IsRequired();
            e.HasKey("Id").HasName("pk_coupon_products");
            e.HasIndex(new[] { "CouponId", "ProductId" }, "ux_coupon_products_coupon_id_product_id").HasDatabaseName("ux_coupon_products_coupon_id_product_id").IsUnique();
            e.HasIndex(new[] { "ProductId" }, "ix_coupon_products_product_id").HasDatabaseName("ix_coupon_products_product_id");
        });

        b.Entity("Elvorysa.Domain.Marketing.CouponCategory", e =>
        {
            e.ToTable("coupon_categories");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("CouponId").HasColumnName("coupon_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("CategoryId").HasColumnName("category_id").HasColumnType("uuid").IsRequired();
            e.HasKey("Id").HasName("pk_coupon_categories");
            e.HasIndex(new[] { "CouponId", "CategoryId" }, "ux_coupon_categories_coupon_id_category_id").HasDatabaseName("ux_coupon_categories_coupon_id_category_id").IsUnique();
            e.HasIndex(new[] { "CategoryId" }, "ix_coupon_categories_category_id").HasDatabaseName("ix_coupon_categories_category_id");
        });

        b.Entity("Elvorysa.Domain.Marketing.CouponUsage", e =>
        {
            e.ToTable("coupon_usages", tb =>
            {
                tb.HasCheckConstraint("ck_coupon_usages_1", "discount >= 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("CouponId").HasColumnName("coupon_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid?>("UserId").HasColumnName("user_id").HasColumnType("uuid");
            e.Property<Guid>("OrderId").HasColumnName("order_id").HasColumnType("uuid").IsRequired();
            e.Property<decimal>("Discount").HasColumnName("discount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<DateTimeOffset>("UsedAt").HasColumnName("used_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.HasKey("Id").HasName("pk_coupon_usages");
            e.HasIndex(new[] { "CouponId", "OrderId" }, "ux_coupon_usages_coupon_id_order_id").HasDatabaseName("ux_coupon_usages_coupon_id_order_id").IsUnique();
            e.HasIndex(new[] { "CouponId", "UserId" }, "ix_coupon_usages_coupon_id_user_id").HasDatabaseName("ix_coupon_usages_coupon_id_user_id");
            e.HasIndex(new[] { "UserId" }, "ix_coupon_usages_user_id").HasDatabaseName("ix_coupon_usages_user_id");
            e.HasIndex(new[] { "OrderId" }, "ix_coupon_usages_order_id").HasDatabaseName("ix_coupon_usages_order_id");
        });

        b.Entity("Elvorysa.Domain.Marketing.Collection", e =>
        {
            e.ToTable("collections");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<string>("Name").HasColumnName("name").HasColumnType("character varying(160)").IsRequired().HasMaxLength(160);
            e.Property<string>("Slug").HasColumnName("slug").HasColumnType("character varying(180)").IsRequired().HasMaxLength(180);
            e.Property<string>("Description").HasColumnName("description").HasColumnType("text");
            e.Property<string>("ImageUrl").HasColumnName("image_url").HasColumnType("text");
            e.Property<int>("DisplayOrder").HasColumnName("display_order").HasColumnType("integer").IsRequired().HasDefaultValueSql("0");
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_collections");
            e.HasIndex(new[] { "Slug" }, "ux_collections_slug").HasDatabaseName("ux_collections_slug").IsUnique();
            e.HasIndex(new[] { "CreatedBy" }, "ix_collections_created_by").HasDatabaseName("ix_collections_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_collections_updated_by").HasDatabaseName("ix_collections_updated_by");
        });

        b.Entity("Elvorysa.Domain.Marketing.CollectionProduct", e =>
        {
            e.ToTable("collection_products");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("CollectionId").HasColumnName("collection_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("ProductId").HasColumnName("product_id").HasColumnType("uuid").IsRequired();
            e.Property<int>("DisplayOrder").HasColumnName("display_order").HasColumnType("integer").IsRequired().HasDefaultValueSql("0");
            e.HasKey("Id").HasName("pk_collection_products");
            e.HasIndex(new[] { "CollectionId", "ProductId" }, "ux_collection_products_collection_id_product_id").HasDatabaseName("ux_collection_products_collection_id_product_id").IsUnique();
            e.HasIndex(new[] { "ProductId" }, "ix_collection_products_product_id").HasDatabaseName("ix_collection_products_product_id");
        });

        b.Entity("Elvorysa.Domain.Marketing.ProductBundle", e =>
        {
            e.ToTable("product_bundles");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<Guid>("ProductId").HasColumnName("product_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("BundleName").HasColumnName("bundle_name").HasColumnType("character varying(200)").IsRequired().HasMaxLength(200);
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_product_bundles");
            e.HasIndex(new[] { "ProductId" }, "ux_product_bundles_product_id").HasDatabaseName("ux_product_bundles_product_id").IsUnique();
            e.HasIndex(new[] { "CreatedBy" }, "ix_product_bundles_created_by").HasDatabaseName("ix_product_bundles_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_product_bundles_updated_by").HasDatabaseName("ix_product_bundles_updated_by");
        });

        b.Entity("Elvorysa.Domain.Marketing.ProductBundleItem", e =>
        {
            e.ToTable("product_bundle_items", tb =>
            {
                tb.HasCheckConstraint("ck_product_bundle_items_1", "quantity > 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("ProductBundleId").HasColumnName("product_bundle_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid>("ProductVariantId").HasColumnName("product_variant_id").HasColumnType("uuid").IsRequired();
            e.Property<int>("Quantity").HasColumnName("quantity").HasColumnType("integer").IsRequired();
            e.HasKey("Id").HasName("pk_product_bundle_items");
            e.HasIndex(new[] { "ProductBundleId", "ProductVariantId" }, "ux_product_bundle_items_product_bundle_id_product_variant_id").HasDatabaseName("ux_product_bundle_items_product_bundle_id_product_variant_id").IsUnique();
            e.HasIndex(new[] { "ProductVariantId" }, "ix_product_bundle_items_product_variant_id").HasDatabaseName("ix_product_bundle_items_product_variant_id");
        });

        b.Entity("Elvorysa.Domain.Content.HomepageSection", e =>
        {
            e.ToTable("homepage_sections");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<string>("Type").HasColumnName("type").HasColumnType("character varying(50)").IsRequired().HasMaxLength(50);
            e.Property<string>("Title").HasColumnName("title").HasColumnType("character varying(200)").IsRequired().HasMaxLength(200);
            e.Property<string>("Subtitle").HasColumnName("subtitle").HasColumnType("character varying(500)").HasMaxLength(500);
            e.Property<int>("DisplayOrder").HasColumnName("display_order").HasColumnType("integer").IsRequired().HasDefaultValueSql("0");
            e.Property<string>("SettingsJson").HasColumnName("settings_json").HasColumnType("jsonb").IsRequired();
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_homepage_sections");
            e.HasIndex(new[] { "IsActive", "DisplayOrder" }, "ix_homepage_sections_is_active_display_order").HasDatabaseName("ix_homepage_sections_is_active_display_order");
            e.HasIndex(new[] { "CreatedBy" }, "ix_homepage_sections_created_by").HasDatabaseName("ix_homepage_sections_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_homepage_sections_updated_by").HasDatabaseName("ix_homepage_sections_updated_by");
        });

        b.Entity("Elvorysa.Domain.Content.HomepageSectionItem", e =>
        {
            e.ToTable("homepage_section_items", tb =>
            {
                tb.HasCheckConstraint("ck_homepage_section_items_1", "num_nonnulls(product_id,category_id,brand_id,collection_id,banner_id) = 1");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid>("HomepageSectionId").HasColumnName("homepage_section_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid?>("ProductId").HasColumnName("product_id").HasColumnType("uuid");
            e.Property<Guid?>("CategoryId").HasColumnName("category_id").HasColumnType("uuid");
            e.Property<Guid?>("BrandId").HasColumnName("brand_id").HasColumnType("uuid");
            e.Property<Guid?>("CollectionId").HasColumnName("collection_id").HasColumnType("uuid");
            e.Property<Guid?>("BannerId").HasColumnName("banner_id").HasColumnType("uuid");
            e.Property<int>("DisplayOrder").HasColumnName("display_order").HasColumnType("integer").IsRequired().HasDefaultValueSql("0");
            e.HasKey("Id").HasName("pk_homepage_section_items");
            e.HasIndex(new[] { "HomepageSectionId", "DisplayOrder" }, "ix_homepage_section_items_homepage_section_id_display_order").HasDatabaseName("ix_homepage_section_items_homepage_section_id_display_order");
            e.HasIndex(new[] { "ProductId" }, "ix_homepage_section_items_product_id").HasDatabaseName("ix_homepage_section_items_product_id");
            e.HasIndex(new[] { "CategoryId" }, "ix_homepage_section_items_category_id").HasDatabaseName("ix_homepage_section_items_category_id");
            e.HasIndex(new[] { "BrandId" }, "ix_homepage_section_items_brand_id").HasDatabaseName("ix_homepage_section_items_brand_id");
            e.HasIndex(new[] { "CollectionId" }, "ix_homepage_section_items_collection_id").HasDatabaseName("ix_homepage_section_items_collection_id");
            e.HasIndex(new[] { "BannerId" }, "ix_homepage_section_items_banner_id").HasDatabaseName("ix_homepage_section_items_banner_id");
        });

        b.Entity("Elvorysa.Domain.Content.Banner", e =>
        {
            e.ToTable("banners", tb =>
            {
                tb.HasCheckConstraint("ck_banners_1", "starts_at IS NULL OR expires_at IS NULL OR expires_at > starts_at");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<string>("Title").HasColumnName("title").HasColumnType("character varying(200)").IsRequired().HasMaxLength(200);
            e.Property<string>("Subtitle").HasColumnName("subtitle").HasColumnType("character varying(500)").HasMaxLength(500);
            e.Property<string>("DesktopImageUrl").HasColumnName("desktop_image_url").HasColumnType("text").IsRequired();
            e.Property<string>("MobileImageUrl").HasColumnName("mobile_image_url").HasColumnType("text");
            e.Property<string>("RedirectUrl").HasColumnName("redirect_url").HasColumnType("text");
            e.Property<DateTimeOffset?>("StartsAt").HasColumnName("starts_at").HasColumnType("timestamp with time zone");
            e.Property<DateTimeOffset?>("ExpiresAt").HasColumnName("expires_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_banners");
            e.HasIndex(new[] { "CreatedBy" }, "ix_banners_created_by").HasDatabaseName("ix_banners_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_banners_updated_by").HasDatabaseName("ix_banners_updated_by");
        });

        b.Entity("Elvorysa.Domain.Content.MediaFile", e =>
        {
            e.ToTable("media_files", tb =>
            {
                tb.HasCheckConstraint("ck_media_files_1", "size_bytes >= 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<string>("Name").HasColumnName("name").HasColumnType("character varying(250)").IsRequired().HasMaxLength(250);
            e.Property<string>("Url").HasColumnName("url").HasColumnType("text").IsRequired();
            e.Property<string>("ContentType").HasColumnName("content_type").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<long>("SizeBytes").HasColumnName("size_bytes").HasColumnType("bigint").IsRequired();
            e.Property<Guid?>("UploadedBy").HasColumnName("uploaded_by").HasColumnType("uuid");
            e.HasKey("Id").HasName("pk_media_files");
            e.HasIndex(new[] { "UploadedBy" }, "ix_media_files_uploaded_by").HasDatabaseName("ix_media_files_uploaded_by");
        });

        b.Entity("Elvorysa.Domain.Rewards.Wallet", e =>
        {
            e.ToTable("wallets", tb =>
            {
                tb.HasCheckConstraint("ck_wallets_1", "balance >= 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid>("UserId").HasColumnName("user_id").HasColumnType("uuid").IsRequired();
            e.Property<decimal>("Balance").HasColumnName("balance").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2).HasDefaultValueSql("0");
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_wallets");
            e.HasIndex(new[] { "UserId" }, "ux_wallets_user_id").HasDatabaseName("ux_wallets_user_id").IsUnique();
        });

        b.Entity("Elvorysa.Domain.Rewards.WalletTransaction", e =>
        {
            e.ToTable("wallet_transactions", tb =>
            {
                tb.HasCheckConstraint("ck_wallet_transactions_1", "type IN ('Credit','Debit','Refund','Adjustment')");
                tb.HasCheckConstraint("ck_wallet_transactions_2", "amount <> 0 AND balance_after >= 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("WalletId").HasColumnName("wallet_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Type").HasColumnName("type").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.Property<decimal>("Amount").HasColumnName("amount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<decimal>("BalanceAfter").HasColumnName("balance_after").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<string>("ReferenceType").HasColumnName("reference_type").HasColumnType("character varying(50)").HasMaxLength(50);
            e.Property<Guid?>("ReferenceId").HasColumnName("reference_id").HasColumnType("uuid");
            e.Property<string>("Description").HasColumnName("description").HasColumnType("text");
            e.Property<string>("IdempotencyKey").HasColumnName("idempotency_key").HasColumnType("character varying(150)").IsRequired().HasMaxLength(150);
            e.HasKey("Id").HasName("pk_wallet_transactions");
            e.HasIndex(new[] { "IdempotencyKey" }, "ux_wallet_transactions_idempotency_key").HasDatabaseName("ux_wallet_transactions_idempotency_key").IsUnique();
            e.HasIndex(new[] { "WalletId", "CreatedAt" }, "ix_wallet_transactions_wallet_id_created_at").HasDatabaseName("ix_wallet_transactions_wallet_id_created_at");
        });

        b.Entity("Elvorysa.Domain.Rewards.LoyaltyAccount", e =>
        {
            e.ToTable("loyalty_accounts", tb =>
            {
                tb.HasCheckConstraint("ck_loyalty_accounts_1", "available_points >= 0 AND lifetime_points >= 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid>("UserId").HasColumnName("user_id").HasColumnType("uuid").IsRequired();
            e.Property<long>("AvailablePoints").HasColumnName("available_points").HasColumnType("bigint").IsRequired().HasDefaultValueSql("0");
            e.Property<long>("LifetimePoints").HasColumnName("lifetime_points").HasColumnType("bigint").IsRequired().HasDefaultValueSql("0");
            e.HasKey("Id").HasName("pk_loyalty_accounts");
            e.HasIndex(new[] { "UserId" }, "ux_loyalty_accounts_user_id").HasDatabaseName("ux_loyalty_accounts_user_id").IsUnique();
        });

        b.Entity("Elvorysa.Domain.Rewards.LoyaltyTransaction", e =>
        {
            e.ToTable("loyalty_transactions", tb =>
            {
                tb.HasCheckConstraint("ck_loyalty_transactions_1", "type IN ('Earn','Redeem','Expire','Refund','Adjustment')");
                tb.HasCheckConstraint("ck_loyalty_transactions_2", "points <> 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("LoyaltyAccountId").HasColumnName("loyalty_account_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Type").HasColumnName("type").HasColumnType("character varying(25)").IsRequired().HasMaxLength(25);
            e.Property<long>("Points").HasColumnName("points").HasColumnType("bigint").IsRequired();
            e.Property<Guid?>("ReferenceId").HasColumnName("reference_id").HasColumnType("uuid");
            e.Property<string>("ReferenceType").HasColumnName("reference_type").HasColumnType("character varying(50)").HasMaxLength(50);
            e.Property<DateTimeOffset?>("ExpiresAt").HasColumnName("expires_at").HasColumnType("timestamp with time zone");
            e.Property<string>("Description").HasColumnName("description").HasColumnType("text");
            e.Property<string>("IdempotencyKey").HasColumnName("idempotency_key").HasColumnType("character varying(150)").IsRequired().HasMaxLength(150);
            e.HasKey("Id").HasName("pk_loyalty_transactions");
            e.HasIndex(new[] { "IdempotencyKey" }, "ux_loyalty_transactions_idempotency_key").HasDatabaseName("ux_loyalty_transactions_idempotency_key").IsUnique();
            e.HasIndex(new[] { "LoyaltyAccountId", "CreatedAt" }, "ix_loyalty_transactions_loyalty_account_id_created_at").HasDatabaseName("ix_loyalty_transactions_loyalty_account_id_created_at");
        });

        b.Entity("Elvorysa.Domain.Rewards.GiftCard", e =>
        {
            e.ToTable("gift_cards", tb =>
            {
                tb.HasCheckConstraint("ck_gift_cards_1", "initial_amount > 0 AND remaining_amount BETWEEN 0 AND initial_amount");
                tb.HasCheckConstraint("ck_gift_cards_2", "status IN ('Active','Redeemed','Expired','Cancelled')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<string>("CodeHash").HasColumnName("code_hash").HasColumnType("character varying(128)").IsRequired().HasMaxLength(128);
            e.Property<decimal>("InitialAmount").HasColumnName("initial_amount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<decimal>("RemainingAmount").HasColumnName("remaining_amount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<Guid?>("PurchasedBy").HasColumnName("purchased_by").HasColumnType("uuid");
            e.Property<DateTimeOffset?>("ExpiresAt").HasColumnName("expires_at").HasColumnType("timestamp with time zone");
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20).HasDefaultValueSql("'Active'");
            e.HasKey("Id").HasName("pk_gift_cards");
            e.HasIndex(new[] { "CodeHash" }, "ux_gift_cards_code_hash").HasDatabaseName("ux_gift_cards_code_hash").IsUnique();
            e.HasIndex(new[] { "PurchasedBy" }, "ix_gift_cards_purchased_by").HasDatabaseName("ix_gift_cards_purchased_by");
        });

        b.Entity("Elvorysa.Domain.Rewards.GiftCardTransaction", e =>
        {
            e.ToTable("gift_card_transactions", tb =>
            {
                tb.HasCheckConstraint("ck_gift_card_transactions_1", "amount <> 0");
                tb.HasCheckConstraint("ck_gift_card_transactions_2", "type IN ('Issue','Redeem','Refund','Adjustment','Expire')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<Guid>("GiftCardId").HasColumnName("gift_card_id").HasColumnType("uuid").IsRequired();
            e.Property<Guid?>("UserId").HasColumnName("user_id").HasColumnType("uuid");
            e.Property<Guid?>("OrderId").HasColumnName("order_id").HasColumnType("uuid");
            e.Property<decimal>("Amount").HasColumnName("amount").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<string>("Type").HasColumnName("type").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.Property<string>("IdempotencyKey").HasColumnName("idempotency_key").HasColumnType("character varying(150)").IsRequired().HasMaxLength(150);
            e.HasKey("Id").HasName("pk_gift_card_transactions");
            e.HasIndex(new[] { "IdempotencyKey" }, "ux_gift_card_transactions_idempotency_key").HasDatabaseName("ux_gift_card_transactions_idempotency_key").IsUnique();
            e.HasIndex(new[] { "GiftCardId", "CreatedAt" }, "ix_gift_card_transactions_gift_card_id_created_at").HasDatabaseName("ix_gift_card_transactions_gift_card_id_created_at");
            e.HasIndex(new[] { "UserId" }, "ix_gift_card_transactions_user_id").HasDatabaseName("ix_gift_card_transactions_user_id");
            e.HasIndex(new[] { "OrderId" }, "ix_gift_card_transactions_order_id").HasDatabaseName("ix_gift_card_transactions_order_id");
        });

        b.Entity("Elvorysa.Domain.Settings.Setting", e =>
        {
            e.ToTable("settings");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<string>("Group").HasColumnName("group").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("Key").HasColumnName("key").HasColumnType("character varying(150)").IsRequired().HasMaxLength(150);
            e.Property<string>("ValueJson").HasColumnName("value_json").HasColumnType("jsonb").IsRequired();
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.HasKey("Id").HasName("pk_settings");
            e.HasIndex(new[] { "Group", "Key" }, "ux_settings_group_key").HasDatabaseName("ux_settings_group_key").IsUnique();
            e.HasIndex(new[] { "UpdatedBy" }, "ix_settings_updated_by").HasDatabaseName("ix_settings_updated_by");
            e.HasData(new { Id = new Guid("10000000-0000-4000-8000-000000000001"), Group = "Store", Key = "Currency", ValueJson = "\"INR\"", CreatedAt = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero) });
            e.HasData(new { Id = new Guid("10000000-0000-4000-8000-000000000002"), Group = "Store", Key = "Country", ValueJson = "\"IN\"", CreatedAt = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero) });
            e.HasData(new { Id = new Guid("10000000-0000-4000-8000-000000000003"), Group = "Store", Key = "BrandName", ValueJson = "\"ELVORYSA\"", CreatedAt = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero) });
            e.HasData(new { Id = new Guid("10000000-0000-4000-8000-000000000004"), Group = "Payments", Key = "OnlineEnabled", ValueJson = "false", CreatedAt = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero) });
            e.HasData(new { Id = new Guid("10000000-0000-4000-8000-000000000005"), Group = "Rewards", Key = "Enabled", ValueJson = "false", CreatedAt = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero) });
        });

        b.Entity("Elvorysa.Domain.Settings.TaxRate", e =>
        {
            e.ToTable("tax_rates", tb =>
            {
                tb.HasCheckConstraint("ck_tax_rates_1", "rate BETWEEN 0 AND 100");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<string>("Name").HasColumnName("name").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<decimal>("Rate").HasColumnName("rate").HasColumnType("numeric(18,4)").IsRequired().HasPrecision(18,4);
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("true");
            e.HasKey("Id").HasName("pk_tax_rates");
            e.HasIndex(new[] { "Name" }, "ux_tax_rates_name").HasDatabaseName("ux_tax_rates_name").IsUnique();
            e.HasIndex(new[] { "CreatedBy" }, "ix_tax_rates_created_by").HasDatabaseName("ix_tax_rates_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_tax_rates_updated_by").HasDatabaseName("ix_tax_rates_updated_by");
        });

        b.Entity("Elvorysa.Domain.Settings.ShippingMethod", e =>
        {
            e.ToTable("shipping_methods", tb =>
            {
                tb.HasCheckConstraint("ck_shipping_methods_1", "charge >= 0 AND (free_shipping_threshold IS NULL OR free_shipping_threshold >= 0) AND (estimated_days IS NULL OR estimated_days >= 0)");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<string>("Name").HasColumnName("name").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<decimal>("Charge").HasColumnName("charge").HasColumnType("numeric(18,2)").IsRequired().HasPrecision(18,2);
            e.Property<decimal?>("FreeShippingThreshold").HasColumnName("free_shipping_threshold").HasColumnType("numeric(18,2)").HasPrecision(18,2);
            e.Property<int?>("EstimatedDays").HasColumnName("estimated_days").HasColumnType("integer");
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.HasKey("Id").HasName("pk_shipping_methods");
            e.HasIndex(new[] { "Name" }, "ux_shipping_methods_name").HasDatabaseName("ux_shipping_methods_name").IsUnique();
            e.HasIndex(new[] { "CreatedBy" }, "ix_shipping_methods_created_by").HasDatabaseName("ix_shipping_methods_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_shipping_methods_updated_by").HasDatabaseName("ix_shipping_methods_updated_by");
        });

        b.Entity("Elvorysa.Domain.Settings.NotificationTemplate", e =>
        {
            e.ToTable("notification_templates", tb =>
            {
                tb.HasCheckConstraint("ck_notification_templates_1", "channel IN ('Email','Sms','Push','InApp')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<bool>("IsDeleted").HasColumnName("is_deleted").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<Guid?>("CreatedBy").HasColumnName("created_by").HasColumnType("uuid");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.Property<string>("Code").HasColumnName("code").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("Channel").HasColumnName("channel").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.Property<string>("Subject").HasColumnName("subject").HasColumnType("character varying(250)").HasMaxLength(250);
            e.Property<string>("Body").HasColumnName("body").HasColumnType("text").IsRequired();
            e.Property<string>("VariablesJson").HasColumnName("variables_json").HasColumnType("jsonb").IsRequired();
            e.Property<bool>("IsActive").HasColumnName("is_active").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.HasKey("Id").HasName("pk_notification_templates");
            e.HasIndex(new[] { "Code", "Channel" }, "ux_notification_templates_code_channel").HasDatabaseName("ux_notification_templates_code_channel").IsUnique();
            e.HasIndex(new[] { "CreatedBy" }, "ix_notification_templates_created_by").HasDatabaseName("ix_notification_templates_created_by");
            e.HasIndex(new[] { "UpdatedBy" }, "ix_notification_templates_updated_by").HasDatabaseName("ix_notification_templates_updated_by");
            e.HasData(new { Id = new Guid("10000000-0000-4000-8000-000000000006"), Code = "WELCOME", Channel = "Email", Subject = "Welcome to ELVORYSA", Body = "Welcome {{FirstName}}.", VariablesJson = "[\"FirstName\"]", IsActive = false, IsDeleted = false, CreatedAt = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero) });
            e.HasData(new { Id = new Guid("10000000-0000-4000-8000-000000000007"), Code = "PASSWORD_RESET", Channel = "Email", Subject = "Reset your password", Body = "Use this link to reset your password: {{ResetUrl}}", VariablesJson = "[\"ResetUrl\"]", IsActive = false, IsDeleted = false, CreatedAt = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero) });
            e.HasData(new { Id = new Guid("10000000-0000-4000-8000-000000000008"), Code = "ORDER_CONFIRMED", Channel = "Email", Subject = "Order {{OrderNumber}} confirmed", Body = "Your order {{OrderNumber}} is confirmed.", VariablesJson = "[\"OrderNumber\"]", IsActive = false, IsDeleted = false, CreatedAt = new DateTimeOffset(2026, 11, 28, 0, 0, 0, TimeSpan.Zero) });
        });

        b.Entity("Elvorysa.Domain.Settings.Notification", e =>
        {
            e.ToTable("notifications");
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid>("UserId").HasColumnName("user_id").HasColumnType("uuid").IsRequired();
            e.Property<string>("Title").HasColumnName("title").HasColumnType("character varying(200)").IsRequired().HasMaxLength(200);
            e.Property<string>("Message").HasColumnName("message").HasColumnType("text").IsRequired();
            e.Property<string>("Type").HasColumnName("type").HasColumnType("character varying(50)").IsRequired().HasMaxLength(50);
            e.Property<bool>("IsRead").HasColumnName("is_read").HasColumnType("boolean").IsRequired().HasDefaultValueSql("false");
            e.Property<DateTimeOffset?>("ReadAt").HasColumnName("read_at").HasColumnType("timestamp with time zone");
            e.HasKey("Id").HasName("pk_notifications");
            e.HasIndex(new[] { "UserId", "IsRead", "CreatedAt" }, "ix_notifications_user_id_is_read_created_at").HasDatabaseName("ix_notifications_user_id_is_read_created_at");
        });

        b.Entity("Elvorysa.Domain.Identity.UserAddress", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_user_addresses_users_user_id");
        });

        b.Entity("Elvorysa.Domain.Identity.RefreshToken", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_refresh_tokens_users_user_id");
            e.HasOne("Elvorysa.Domain.Identity.RefreshToken", null).WithMany(null).HasForeignKey("ReplacedByTokenId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_refresh_tokens_refresh_tokens_replaced_by_token_id");
        });

        b.Entity("Elvorysa.Domain.Identity.PasswordResetToken", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_password_reset_tokens_users_user_id");
        });

        b.Entity("Elvorysa.Domain.Identity.UserActivityLog", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_user_activity_logs_users_user_id");
        });

        b.Entity("Elvorysa.Domain.Catalog.Category", e =>
        {
            e.HasOne("Elvorysa.Domain.Catalog.Category", null).WithMany(null).HasForeignKey("ParentId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_categories_categories_parent_id");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_categories_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_categories_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Catalog.Brand", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_brands_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_brands_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Catalog.AttributeDefinition", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_attributes_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_attributes_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Catalog.AttributeValue", e =>
        {
            e.HasOne("Elvorysa.Domain.Catalog.AttributeDefinition", null).WithMany(null).HasForeignKey("AttributeId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_attribute_values_attributes_attribute_id");
        });

        b.Entity("Elvorysa.Domain.Catalog.CategoryAttribute", e =>
        {
            e.HasOne("Elvorysa.Domain.Catalog.Category", null).WithMany(null).HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_category_attributes_categories_category_id");
            e.HasOne("Elvorysa.Domain.Catalog.AttributeDefinition", null).WithMany(null).HasForeignKey("AttributeId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_category_attributes_attributes_attribute_id");
        });

        b.Entity("Elvorysa.Domain.Catalog.Product", e =>
        {
            e.HasOne("Elvorysa.Domain.Catalog.Brand", null).WithMany(null).HasForeignKey("BrandId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_products_brands_brand_id");
            e.HasOne("Elvorysa.Domain.Settings.TaxRate", null).WithMany(null).HasForeignKey("TaxRateId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_products_tax_rates_tax_rate_id");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_products_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_products_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Catalog.ProductCategory", e =>
        {
            e.HasOne("Elvorysa.Domain.Catalog.Product", null).WithMany(null).HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_categories_products_product_id");
            e.HasOne("Elvorysa.Domain.Catalog.Category", null).WithMany(null).HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_categories_categories_category_id");
        });

        b.Entity("Elvorysa.Domain.Catalog.ProductAttribute", e =>
        {
            e.HasOne("Elvorysa.Domain.Catalog.Product", null).WithMany(null).HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_attributes_products_product_id");
            e.HasOne("Elvorysa.Domain.Catalog.AttributeDefinition", null).WithMany(null).HasForeignKey("AttributeId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_attributes_attributes_attribute_id");
            e.HasOne("Elvorysa.Domain.Catalog.AttributeValue", null).WithMany().HasForeignKey("AttributeValueId", "AttributeId").HasPrincipalKey("Id", "AttributeId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_attributes_attribute_values_attribute_value_4e9672c4");
        });

        b.Entity("Elvorysa.Domain.Catalog.ProductVariant", e =>
        {
            e.HasOne("Elvorysa.Domain.Catalog.Product", null).WithMany(null).HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_variants_products_product_id");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_variants_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_variants_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Catalog.ProductVariantAttribute", e =>
        {
            e.HasOne("Elvorysa.Domain.Catalog.ProductVariant", null).WithMany(null).HasForeignKey("ProductVariantId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_variant_attributes_product_variants_product_fd3a047f");
            e.HasOne("Elvorysa.Domain.Catalog.AttributeDefinition", null).WithMany(null).HasForeignKey("AttributeId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_variant_attributes_attributes_attribute_id");
            e.HasOne("Elvorysa.Domain.Catalog.AttributeValue", null).WithMany().HasForeignKey("AttributeValueId", "AttributeId").HasPrincipalKey("Id", "AttributeId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_variant_attributes_attribute_values_attribu_915cb582");
        });

        b.Entity("Elvorysa.Domain.Catalog.ProductImage", e =>
        {
            e.HasOne("Elvorysa.Domain.Catalog.Product", null).WithMany(null).HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_images_products_product_id");
            e.HasOne("Elvorysa.Domain.Catalog.ProductVariant", null).WithMany().HasForeignKey("ProductVariantId", "ProductId").HasPrincipalKey("Id", "ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_images_product_variants_product_variant_id__6980278a");
        });

        b.Entity("Elvorysa.Domain.Catalog.Inventory", e =>
        {
            e.HasOne("Elvorysa.Domain.Catalog.ProductVariant", null).WithOne(null).HasForeignKey("Elvorysa.Domain.Catalog.Inventory", "ProductVariantId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_inventory_product_variants_product_variant_id");
        });

        b.Entity("Elvorysa.Domain.Inventory.InventoryTransaction", e =>
        {
            e.HasOne("Elvorysa.Domain.Catalog.ProductVariant", null).WithMany(null).HasForeignKey("ProductVariantId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_inventory_transactions_product_variants_product_variant_id");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_inventory_transactions_users_created_by");
        });

        b.Entity("Elvorysa.Domain.Shopping.Cart", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_carts_users_user_id");
            e.HasOne("Elvorysa.Domain.Marketing.Coupon", null).WithMany(null).HasForeignKey("CouponId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_carts_coupons_coupon_id");
        });

        b.Entity("Elvorysa.Domain.Shopping.CartItem", e =>
        {
            e.HasOne("Elvorysa.Domain.Shopping.Cart", null).WithMany(null).HasForeignKey("CartId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_cart_items_carts_cart_id");
            e.HasOne("Elvorysa.Domain.Catalog.ProductVariant", null).WithMany(null).HasForeignKey("ProductVariantId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_cart_items_product_variants_product_variant_id");
        });

        b.Entity("Elvorysa.Domain.Shopping.Wishlist", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_wishlists_users_user_id");
            e.HasOne("Elvorysa.Domain.Catalog.Product", null).WithMany(null).HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_wishlists_products_product_id");
        });

        b.Entity("Elvorysa.Domain.Shopping.RecentlyViewedProduct", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_recently_viewed_products_users_user_id");
            e.HasOne("Elvorysa.Domain.Catalog.Product", null).WithMany(null).HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_recently_viewed_products_products_product_id");
        });

        b.Entity("Elvorysa.Domain.Shopping.ProductComparison", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_comparisons_users_user_id");
            e.HasOne("Elvorysa.Domain.Catalog.Product", null).WithMany(null).HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_comparisons_products_product_id");
        });

        b.Entity("Elvorysa.Domain.Shopping.ProductReview", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_reviews_users_user_id");
            e.HasOne("Elvorysa.Domain.Catalog.Product", null).WithMany(null).HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_reviews_products_product_id");
            e.HasOne("Elvorysa.Domain.Orders.OrderItem", null).WithMany(null).HasForeignKey("OrderItemId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_reviews_order_items_order_item_id");
        });

        b.Entity("Elvorysa.Domain.Shopping.ProductReviewImage", e =>
        {
            e.HasOne("Elvorysa.Domain.Shopping.ProductReview", null).WithMany(null).HasForeignKey("ProductReviewId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_review_images_product_reviews_product_review_id");
        });

        b.Entity("Elvorysa.Domain.Orders.Order", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_orders_users_user_id");
        });

        b.Entity("Elvorysa.Domain.Orders.OrderItem", e =>
        {
            e.HasOne("Elvorysa.Domain.Orders.Order", null).WithMany(null).HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_order_items_orders_order_id");
            e.HasOne("Elvorysa.Domain.Catalog.ProductVariant", null).WithMany(null).HasForeignKey("ProductVariantId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_order_items_product_variants_product_variant_id");
        });

        b.Entity("Elvorysa.Domain.Orders.OrderAddress", e =>
        {
            e.HasOne("Elvorysa.Domain.Orders.Order", null).WithMany(null).HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_order_addresses_orders_order_id");
        });

        b.Entity("Elvorysa.Domain.Orders.OrderStatusHistory", e =>
        {
            e.HasOne("Elvorysa.Domain.Orders.Order", null).WithMany(null).HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_order_status_history_orders_order_id");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("ChangedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_order_status_history_users_changed_by");
        });

        b.Entity("Elvorysa.Domain.Orders.OrderNote", e =>
        {
            e.HasOne("Elvorysa.Domain.Orders.Order", null).WithMany(null).HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_order_notes_orders_order_id");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_order_notes_users_user_id");
        });

        b.Entity("Elvorysa.Domain.Fulfillment.Payment", e =>
        {
            e.HasOne("Elvorysa.Domain.Orders.Order", null).WithMany(null).HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_payments_orders_order_id");
        });

        b.Entity("Elvorysa.Domain.Fulfillment.PaymentTransaction", e =>
        {
            e.HasOne("Elvorysa.Domain.Fulfillment.Payment", null).WithMany(null).HasForeignKey("PaymentId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_payment_transactions_payments_payment_id");
        });

        b.Entity("Elvorysa.Domain.Fulfillment.Shipment", e =>
        {
            e.HasOne("Elvorysa.Domain.Orders.Order", null).WithMany(null).HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_shipments_orders_order_id");
        });

        b.Entity("Elvorysa.Domain.Fulfillment.ShipmentItem", e =>
        {
            e.HasOne("Elvorysa.Domain.Fulfillment.Shipment", null).WithMany(null).HasForeignKey("ShipmentId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_shipment_items_shipments_shipment_id");
            e.HasOne("Elvorysa.Domain.Orders.OrderItem", null).WithMany(null).HasForeignKey("OrderItemId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_shipment_items_order_items_order_item_id");
        });

        b.Entity("Elvorysa.Domain.Fulfillment.ShipmentTrackingHistory", e =>
        {
            e.HasOne("Elvorysa.Domain.Fulfillment.Shipment", null).WithMany(null).HasForeignKey("ShipmentId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_shipment_tracking_history_shipments_shipment_id");
        });

        b.Entity("Elvorysa.Domain.Fulfillment.Invoice", e =>
        {
            e.HasOne("Elvorysa.Domain.Orders.Order", null).WithMany(null).HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_invoices_orders_order_id");
        });

        b.Entity("Elvorysa.Domain.Returns.ReturnRequest", e =>
        {
            e.HasOne("Elvorysa.Domain.Orders.Order", null).WithMany(null).HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_return_requests_orders_order_id");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_return_requests_users_user_id");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("ApprovedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_return_requests_users_approved_by");
        });

        b.Entity("Elvorysa.Domain.Returns.ReturnItem", e =>
        {
            e.HasOne("Elvorysa.Domain.Returns.ReturnRequest", null).WithMany(null).HasForeignKey("ReturnRequestId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_return_items_return_requests_return_request_id");
            e.HasOne("Elvorysa.Domain.Orders.OrderItem", null).WithMany(null).HasForeignKey("OrderItemId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_return_items_order_items_order_item_id");
        });

        b.Entity("Elvorysa.Domain.Returns.ReturnImage", e =>
        {
            e.HasOne("Elvorysa.Domain.Returns.ReturnRequest", null).WithMany(null).HasForeignKey("ReturnRequestId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_return_images_return_requests_return_request_id");
        });

        b.Entity("Elvorysa.Domain.Returns.Refund", e =>
        {
            e.HasOne("Elvorysa.Domain.Returns.ReturnRequest", null).WithMany(null).HasForeignKey("ReturnRequestId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_refunds_return_requests_return_request_id");
            e.HasOne("Elvorysa.Domain.Fulfillment.Payment", null).WithMany(null).HasForeignKey("PaymentId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_refunds_payments_payment_id");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("ApprovedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_refunds_users_approved_by");
        });

        b.Entity("Elvorysa.Domain.Marketing.Coupon", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_coupons_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_coupons_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Marketing.CouponProduct", e =>
        {
            e.HasOne("Elvorysa.Domain.Marketing.Coupon", null).WithMany(null).HasForeignKey("CouponId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_coupon_products_coupons_coupon_id");
            e.HasOne("Elvorysa.Domain.Catalog.Product", null).WithMany(null).HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_coupon_products_products_product_id");
        });

        b.Entity("Elvorysa.Domain.Marketing.CouponCategory", e =>
        {
            e.HasOne("Elvorysa.Domain.Marketing.Coupon", null).WithMany(null).HasForeignKey("CouponId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_coupon_categories_coupons_coupon_id");
            e.HasOne("Elvorysa.Domain.Catalog.Category", null).WithMany(null).HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_coupon_categories_categories_category_id");
        });

        b.Entity("Elvorysa.Domain.Marketing.CouponUsage", e =>
        {
            e.HasOne("Elvorysa.Domain.Marketing.Coupon", null).WithMany(null).HasForeignKey("CouponId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_coupon_usages_coupons_coupon_id");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_coupon_usages_users_user_id");
            e.HasOne("Elvorysa.Domain.Orders.Order", null).WithMany(null).HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_coupon_usages_orders_order_id");
        });

        b.Entity("Elvorysa.Domain.Marketing.Collection", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_collections_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_collections_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Marketing.CollectionProduct", e =>
        {
            e.HasOne("Elvorysa.Domain.Marketing.Collection", null).WithMany(null).HasForeignKey("CollectionId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_collection_products_collections_collection_id");
            e.HasOne("Elvorysa.Domain.Catalog.Product", null).WithMany(null).HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_collection_products_products_product_id");
        });

        b.Entity("Elvorysa.Domain.Marketing.ProductBundle", e =>
        {
            e.HasOne("Elvorysa.Domain.Catalog.Product", null).WithMany(null).HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_bundles_products_product_id");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_bundles_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_bundles_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Marketing.ProductBundleItem", e =>
        {
            e.HasOne("Elvorysa.Domain.Marketing.ProductBundle", null).WithMany(null).HasForeignKey("ProductBundleId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_bundle_items_product_bundles_product_bundle_id");
            e.HasOne("Elvorysa.Domain.Catalog.ProductVariant", null).WithMany(null).HasForeignKey("ProductVariantId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_product_bundle_items_product_variants_product_variant_id");
        });

        b.Entity("Elvorysa.Domain.Content.HomepageSection", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_homepage_sections_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_homepage_sections_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Content.HomepageSectionItem", e =>
        {
            e.HasOne("Elvorysa.Domain.Content.HomepageSection", null).WithMany(null).HasForeignKey("HomepageSectionId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_homepage_section_items_homepage_sections_homepage_section_id");
            e.HasOne("Elvorysa.Domain.Catalog.Product", null).WithMany(null).HasForeignKey("ProductId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_homepage_section_items_products_product_id");
            e.HasOne("Elvorysa.Domain.Catalog.Category", null).WithMany(null).HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_homepage_section_items_categories_category_id");
            e.HasOne("Elvorysa.Domain.Catalog.Brand", null).WithMany(null).HasForeignKey("BrandId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_homepage_section_items_brands_brand_id");
            e.HasOne("Elvorysa.Domain.Marketing.Collection", null).WithMany(null).HasForeignKey("CollectionId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_homepage_section_items_collections_collection_id");
            e.HasOne("Elvorysa.Domain.Content.Banner", null).WithMany(null).HasForeignKey("BannerId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_homepage_section_items_banners_banner_id");
        });

        b.Entity("Elvorysa.Domain.Content.Banner", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_banners_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_banners_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Content.MediaFile", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UploadedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_media_files_users_uploaded_by");
        });

        b.Entity("Elvorysa.Domain.Rewards.Wallet", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_wallets_users_user_id");
        });

        b.Entity("Elvorysa.Domain.Rewards.WalletTransaction", e =>
        {
            e.HasOne("Elvorysa.Domain.Rewards.Wallet", null).WithMany(null).HasForeignKey("WalletId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_wallet_transactions_wallets_wallet_id");
        });

        b.Entity("Elvorysa.Domain.Rewards.LoyaltyAccount", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_loyalty_accounts_users_user_id");
        });

        b.Entity("Elvorysa.Domain.Rewards.LoyaltyTransaction", e =>
        {
            e.HasOne("Elvorysa.Domain.Rewards.LoyaltyAccount", null).WithMany(null).HasForeignKey("LoyaltyAccountId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_loyalty_transactions_loyalty_accounts_loyalty_account_id");
        });

        b.Entity("Elvorysa.Domain.Rewards.GiftCard", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("PurchasedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_gift_cards_users_purchased_by");
        });

        b.Entity("Elvorysa.Domain.Rewards.GiftCardTransaction", e =>
        {
            e.HasOne("Elvorysa.Domain.Rewards.GiftCard", null).WithMany(null).HasForeignKey("GiftCardId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_gift_card_transactions_gift_cards_gift_card_id");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_gift_card_transactions_users_user_id");
            e.HasOne("Elvorysa.Domain.Orders.Order", null).WithMany(null).HasForeignKey("OrderId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_gift_card_transactions_orders_order_id");
        });

        b.Entity("Elvorysa.Domain.Settings.Setting", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_settings_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Settings.TaxRate", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_tax_rates_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_tax_rates_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Settings.ShippingMethod", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_shipping_methods_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_shipping_methods_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Settings.NotificationTemplate", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("CreatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_notification_templates_users_created_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_notification_templates_users_updated_by");
        });

        b.Entity("Elvorysa.Domain.Settings.Notification", e =>
        {
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany(null).HasForeignKey("UserId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_notifications_users_user_id");
        });
    }
}
