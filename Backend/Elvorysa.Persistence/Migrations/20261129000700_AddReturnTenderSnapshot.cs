using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;
[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261129000700_AddReturnTenderSnapshot")]
public sealed class AddReturnTenderSnapshot:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("ALTER TABLE return_items ADD COLUMN tender_allocation_json jsonb NULL;");
    protected override void Down(MigrationBuilder b)=>b.Sql("ALTER TABLE return_items DROP COLUMN tender_allocation_json;");
    protected override void BuildTargetModel(ModelBuilder b)=>RewardLifecycleSchemaModel.Build(b);
}
internal static class RewardLifecycleSchemaModel
{
    internal static void Build(ModelBuilder b){RewardTenderSchemaModel.Build(b);Configure(b);}
    internal static void Configure(ModelBuilder b)=>b.Entity("Elvorysa.Domain.Returns.ReturnItem").Property<string>("TenderAllocationJson").HasColumnName("tender_allocation_json").HasColumnType("jsonb");
}
