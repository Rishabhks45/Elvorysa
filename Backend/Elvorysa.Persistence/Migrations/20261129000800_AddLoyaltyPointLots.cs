using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;
[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261129000800_AddLoyaltyPointLots")]
public sealed class AddLoyaltyPointLots:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("""
        CREATE TABLE loyalty_point_lots (
            id uuid PRIMARY KEY,
            loyalty_account_id uuid NOT NULL REFERENCES loyalty_accounts(id) ON DELETE RESTRICT,
            source_transaction_id uuid NULL REFERENCES loyalty_transactions(id) ON DELETE RESTRICT,
            original_points bigint NOT NULL,
            remaining_points bigint NOT NULL,
            created_at timestamptz NOT NULL,
            expires_at timestamptz NULL,
            CONSTRAINT ck_loyalty_lots_points CHECK(original_points > 0 AND remaining_points BETWEEN 0 AND original_points)
        );
        CREATE INDEX ix_loyalty_lots_account ON loyalty_point_lots(loyalty_account_id);
        CREATE INDEX ix_loyalty_lots_expiry ON loyalty_point_lots(expires_at);
        CREATE UNIQUE INDEX ux_loyalty_lots_source ON loyalty_point_lots(source_transaction_id);
        """);
    protected override void Down(MigrationBuilder b)=>b.Sql("DROP TABLE loyalty_point_lots;");
    protected override void BuildTargetModel(ModelBuilder b)=>LoyaltyLotsSchemaModel.Build(b);
}
internal static class LoyaltyLotsSchemaModel
{
    internal static void Build(ModelBuilder b){RewardLifecycleSchemaModel.Build(b);Configure(b);}
    internal static void Configure(ModelBuilder b)
    {
        b.Entity("Elvorysa.Domain.Rewards.LoyaltyPointLot",e=>
        {
            e.ToTable("loyalty_point_lots",t=>t.HasCheckConstraint("ck_loyalty_lots_points","original_points > 0 AND remaining_points BETWEEN 0 AND original_points"));
            e.Property<Guid>("Id").HasColumnName("id").ValueGeneratedNever();
            e.Property<Guid>("LoyaltyAccountId").HasColumnName("loyalty_account_id");
            e.Property<Guid?>("SourceTransactionId").HasColumnName("source_transaction_id");
            e.Property<long>("OriginalPoints").HasColumnName("original_points");
            e.Property<long>("RemainingPoints").HasColumnName("remaining_points");
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone");
            e.Property<DateTimeOffset?>("ExpiresAt").HasColumnName("expires_at").HasColumnType("timestamp with time zone");
            e.HasKey("Id").HasName("pk_loyalty_point_lots");
            e.HasIndex("LoyaltyAccountId").HasDatabaseName("ix_loyalty_lots_account");
            e.HasIndex("ExpiresAt").HasDatabaseName("ix_loyalty_lots_expiry");
            e.HasIndex("SourceTransactionId").IsUnique().HasDatabaseName("ux_loyalty_lots_source");
            e.HasOne("Elvorysa.Domain.Rewards.LoyaltyAccount",null).WithMany(null).HasForeignKey("LoyaltyAccountId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("loyalty_point_lots_loyalty_account_id_fkey");
            e.HasOne("Elvorysa.Domain.Rewards.LoyaltyTransaction",null).WithMany(null).HasForeignKey("SourceTransactionId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("loyalty_point_lots_source_transaction_id_fkey");
        });
    }
}
