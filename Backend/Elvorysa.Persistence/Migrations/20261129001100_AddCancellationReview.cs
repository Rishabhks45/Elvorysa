using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;
[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261129001100_AddCancellationReview")]
public sealed class AddCancellationReview:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("ALTER TABLE orders ADD COLUMN cancellation_requested_at timestamptz NULL;");
    protected override void Down(MigrationBuilder b)=>b.Sql("ALTER TABLE orders DROP COLUMN cancellation_requested_at;");
    protected override void BuildTargetModel(ModelBuilder b)=>CancellationReviewSchemaModel.Build(b);
}
internal static class CancellationReviewSchemaModel
{
    internal static void Build(ModelBuilder b){ReturnWindowSchemaModel.Build(b);Configure(b);}
    internal static void Configure(ModelBuilder b)=>b.Entity("Elvorysa.Domain.Orders.Order").Property<DateTimeOffset?>("CancellationRequestedAt").HasColumnName("cancellation_requested_at").HasColumnType("timestamp with time zone");
}
