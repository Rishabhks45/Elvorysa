using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Elvorysa.Persistence.Migrations;
[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261129000300_AddGstOrderSnapshots")]
public sealed class AddGstOrderSnapshots:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("""
        ALTER TABLE orders ADD COLUMN gst_seller_snapshot jsonb NULL;
        ALTER TABLE order_items ADD COLUMN hsn_snapshot character varying(20) NULL;
        """);
    protected override void Down(MigrationBuilder b)=>b.Sql("""
        ALTER TABLE order_items DROP COLUMN hsn_snapshot;
        ALTER TABLE orders DROP COLUMN gst_seller_snapshot;
        """);
    protected override void BuildTargetModel(ModelBuilder b)=>GstInvoiceSchemaModel.Build(b);
}
internal static class GstInvoiceSchemaModel
{
    internal static void Build(ModelBuilder b)
    {
        WebhookSchemaModel.Build(b);
        b.Entity("Elvorysa.Domain.Orders.Order").Property<string>("GstSellerSnapshot").HasColumnName("gst_seller_snapshot").HasColumnType("jsonb");
        b.Entity("Elvorysa.Domain.Orders.OrderItem").Property<string>("HsnSnapshot").HasColumnName("hsn_snapshot").HasColumnType("character varying(20)").HasMaxLength(20);
    }
}
