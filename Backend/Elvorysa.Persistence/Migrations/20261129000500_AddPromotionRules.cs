using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;
[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261129000500_AddPromotionRules")]
public sealed class AddPromotionRules:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("""
        ALTER TABLE product_bundles ADD COLUMN bundle_price numeric(18,2) NULL CHECK (bundle_price > 0);
        ALTER TABLE orders ADD COLUMN bundle_snapshot jsonb NULL;
        ALTER TABLE coupons ADD COLUMN automatic boolean NOT NULL DEFAULT false,
            ADD COLUMN min_quantity integer NOT NULL DEFAULT 1,
            ADD COLUMN buy_quantity integer NULL,
            ADD COLUMN get_quantity integer NULL;
        ALTER TABLE coupons ADD CONSTRAINT ck_coupon_promotion_quantities CHECK (
            min_quantity BETWEEN 1 AND 1000 AND
            ((buy_quantity IS NULL AND get_quantity IS NULL) OR
            (automatic AND discount_type='Percentage' AND discount_value=100 AND buy_quantity IS NOT NULL AND get_quantity IS NOT NULL AND buy_quantity>0 AND get_quantity>0 AND buy_quantity+get_quantity<=20)));
        """);
    protected override void Down(MigrationBuilder b)=>b.Sql("""
        ALTER TABLE orders DROP COLUMN bundle_snapshot;
        ALTER TABLE product_bundles DROP COLUMN bundle_price;
        ALTER TABLE coupons DROP CONSTRAINT ck_coupon_promotion_quantities,
            DROP COLUMN automatic, DROP COLUMN min_quantity, DROP COLUMN buy_quantity, DROP COLUMN get_quantity;
        """);
    protected override void BuildTargetModel(ModelBuilder b)=>PromotionSchemaModel.Build(b);
}
internal static class PromotionSchemaModel
{
    internal static void Build(ModelBuilder b){EmailNotificationSchemaModel.Build(b);Configure(b);}
    internal static void Configure(ModelBuilder b)
    {
        b.Entity("Elvorysa.Domain.Marketing.ProductBundle").Property<decimal?>("BundlePrice").HasColumnName("bundle_price").HasColumnType("numeric(18,2)");
        b.Entity("Elvorysa.Domain.Orders.Order").Property<string>("BundleSnapshot").HasColumnName("bundle_snapshot").HasColumnType("jsonb");
        var e=b.Entity("Elvorysa.Domain.Marketing.Coupon");
        e.Property<bool>("Automatic").HasColumnName("automatic").HasDefaultValue(false);
        e.Property<int>("MinQuantity").HasColumnName("min_quantity").HasDefaultValue(1);
        e.Property<int?>("BuyQuantity").HasColumnName("buy_quantity");
        e.Property<int?>("GetQuantity").HasColumnName("get_quantity");
        e.ToTable("coupons",t=>t.HasCheckConstraint("ck_coupon_promotion_quantities","min_quantity BETWEEN 1 AND 1000 AND ((buy_quantity IS NULL AND get_quantity IS NULL) OR (automatic AND discount_type='Percentage' AND discount_value=100 AND buy_quantity IS NOT NULL AND get_quantity IS NOT NULL AND buy_quantity>0 AND get_quantity>0 AND buy_quantity+get_quantity<=20))"));
    }
}
