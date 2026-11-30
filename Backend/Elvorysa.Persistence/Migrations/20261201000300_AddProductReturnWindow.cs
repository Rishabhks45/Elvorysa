using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;
[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261201000300_AddProductReturnWindow")]
public sealed class AddProductReturnWindow:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("""
        ALTER TABLE products ADD COLUMN return_window_days integer NULL;
        ALTER TABLE order_items ADD COLUMN return_window_days_snapshot integer NULL;
        """);
    protected override void Down(MigrationBuilder b)=>b.Sql("""
        ALTER TABLE order_items DROP COLUMN return_window_days_snapshot;
        ALTER TABLE products DROP COLUMN return_window_days;
        """);
    protected override void BuildTargetModel(ModelBuilder b)=>ProductReturnWindowSchemaModel.Build(b);
}
internal static class ProductReturnWindowSchemaModel
{
    internal static void Build(ModelBuilder b){EmailVerificationSchemaModel.Build(b);Configure(b);}
    internal static void Configure(ModelBuilder b)
    {
        b.Entity("Elvorysa.Domain.Catalog.Product").Property<int?>("ReturnWindowDays").HasColumnName("return_window_days").HasColumnType("integer");
        b.Entity("Elvorysa.Domain.Orders.OrderItem").Property<int?>("ReturnWindowDaysSnapshot").HasColumnName("return_window_days_snapshot").HasColumnType("integer");
    }
}
