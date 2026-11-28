using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Elvorysa.Persistence.Migrations;

[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261129000100_AddPaymentGatewayConfigurations")]
public sealed class AddPaymentGatewayConfigurations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
CREATE TABLE payment_gateway_configurations (
    id uuid NOT NULL,
    provider varchar(30) NOT NULL,
    mode varchar(10) NOT NULL,
    key_id varchar(150) NOT NULL,
    key_secret_encrypted text NOT NULL,
    webhook_secret_encrypted text NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    updated_at timestamptz NULL,
    updated_by uuid NULL,
    CONSTRAINT pk_payment_gateway_configurations PRIMARY KEY (id),
    CONSTRAINT ck_payment_gateway_provider CHECK (provider = 'Razorpay'),
    CONSTRAINT ck_payment_gateway_mode CHECK (mode IN ('Test','Live')),
    CONSTRAINT fk_payment_gateway_configurations_users_updated_by FOREIGN KEY (updated_by) REFERENCES users(id) ON DELETE RESTRICT
);
CREATE UNIQUE INDEX ux_payment_gateway_configurations_provider_mode ON payment_gateway_configurations(provider, mode);
CREATE INDEX ix_payment_gateway_configurations_updated_by ON payment_gateway_configurations(updated_by);
""");

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("DROP TABLE payment_gateway_configurations;");
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => PaymentGatewaySchemaModel.Build(modelBuilder);
}

// Frozen target model. Keep independent of mutable runtime mappings.
internal static class PaymentGatewaySchemaModel
{
    internal static void Build(ModelBuilder b)
    {
        InitialSchemaModel.Build(b);
        b.Entity("Elvorysa.Domain.Settings.PaymentGatewayConfiguration", e =>
        {
            e.ToTable("payment_gateway_configurations", t =>
            {
                t.HasCheckConstraint("ck_payment_gateway_provider", "provider = 'Razorpay'");
                t.HasCheckConstraint("ck_payment_gateway_mode", "mode IN ('Test','Live')");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<string>("Provider").HasColumnName("provider").HasColumnType("character varying(30)").IsRequired().HasMaxLength(30);
            e.Property<string>("Mode").HasColumnName("mode").HasColumnType("character varying(10)").IsRequired().HasMaxLength(10);
            e.Property<string>("KeyId").HasColumnName("key_id").HasColumnType("character varying(150)").IsRequired().HasMaxLength(150);
            e.Property<string>("KeySecretEncrypted").HasColumnName("key_secret_encrypted").HasColumnType("text").IsRequired();
            e.Property<string>("WebhookSecretEncrypted").HasColumnName("webhook_secret_encrypted").HasColumnType("text");
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property<DateTimeOffset?>("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property<Guid?>("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.HasKey("Id").HasName("pk_payment_gateway_configurations");
            e.HasIndex(new[] { "Provider", "Mode" }, "ux_payment_gateway_configurations_provider_mode").HasDatabaseName("ux_payment_gateway_configurations_provider_mode").IsUnique();
            e.HasIndex(new[] { "UpdatedBy" }, "ix_payment_gateway_configurations_updated_by").HasDatabaseName("ix_payment_gateway_configurations_updated_by");
            e.HasOne("Elvorysa.Domain.Identity.User", null).WithMany().HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_payment_gateway_configurations_users_updated_by");
        });
    }
}
