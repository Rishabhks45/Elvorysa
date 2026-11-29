using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;
[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261129001000_AddReturnWindow")]
public sealed class AddReturnWindow:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("ALTER TABLE orders ADD COLUMN return_window_days integer NULL;");
    protected override void Down(MigrationBuilder b)=>b.Sql("ALTER TABLE orders DROP COLUMN return_window_days;");
    protected override void BuildTargetModel(ModelBuilder b)=>ReturnWindowSchemaModel.Build(b);
}
internal static class ReturnWindowSchemaModel
{
    internal static void Build(ModelBuilder b){CreditNoteSchemaModel.Build(b);Configure(b);}
    internal static void Configure(ModelBuilder b)=>b.Entity("Elvorysa.Domain.Orders.Order").Property<int?>("ReturnWindowDays").HasColumnName("return_window_days").HasColumnType("integer");
}
