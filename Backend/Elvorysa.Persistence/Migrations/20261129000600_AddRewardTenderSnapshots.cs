using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;

[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261129000600_AddRewardTenderSnapshots")]
public sealed class AddRewardTenderSnapshots:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("""
        ALTER TABLE orders ADD COLUMN tender_allocation_json jsonb NULL;
        ALTER TABLE refunds ADD COLUMN tender_allocation_json jsonb NULL;
        """);
    protected override void Down(MigrationBuilder b)=>b.Sql("""
        ALTER TABLE refunds DROP COLUMN tender_allocation_json;
        ALTER TABLE orders DROP COLUMN tender_allocation_json;
        """);
    protected override void BuildTargetModel(ModelBuilder b)=>RewardTenderSchemaModel.Build(b);
}
internal static class RewardTenderSchemaModel
{
    internal static void Build(ModelBuilder b){PromotionSchemaModel.Build(b);Configure(b);}
    internal static void Configure(ModelBuilder b)
    {
        b.Entity("Elvorysa.Domain.Orders.Order").Property<string>("TenderAllocationJson").HasColumnName("tender_allocation_json").HasColumnType("jsonb");
        b.Entity("Elvorysa.Domain.Returns.Refund").Property<string>("TenderAllocationJson").HasColumnName("tender_allocation_json").HasColumnType("jsonb");
    }
}
