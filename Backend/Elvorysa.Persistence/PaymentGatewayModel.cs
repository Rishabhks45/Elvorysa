using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence;
internal static class PaymentGatewayModel
{
    internal static void Configure(ModelBuilder b)
    {
        b.Entity(typeof(Elvorysa.Domain.Settings.PaymentGatewayConfiguration), e =>
        {
            e.ToTable("payment_gateway_configurations", t =>
            {
                t.HasCheckConstraint("ck_payment_gateway_provider", "provider = 'Razorpay'");
                t.HasCheckConstraint("ck_payment_gateway_mode", "mode IN ('Test','Live')");
            });
            e.Property("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property("Provider").HasColumnName("provider").HasColumnType("character varying(30)").IsRequired().HasMaxLength(30);
            e.Property("Mode").HasColumnName("mode").HasColumnType("character varying(10)").IsRequired().HasMaxLength(10);
            e.Property("KeyId").HasColumnName("key_id").HasColumnType("character varying(150)").IsRequired().HasMaxLength(150);
            e.Property("KeySecretEncrypted").HasColumnName("key_secret_encrypted").HasColumnType("text").IsRequired();
            e.Property("WebhookSecretEncrypted").HasColumnName("webhook_secret_encrypted").HasColumnType("text");
            e.Property("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone").IsRequired().HasDefaultValueSql("now()");
            e.Property("UpdatedAt").HasColumnName("updated_at").HasColumnType("timestamp with time zone");
            e.Property("UpdatedBy").HasColumnName("updated_by").HasColumnType("uuid");
            e.HasKey("Id").HasName("pk_payment_gateway_configurations");
            e.HasIndex(new[] { "Provider", "Mode" }, "ux_payment_gateway_configurations_provider_mode").HasDatabaseName("ux_payment_gateway_configurations_provider_mode").IsUnique();
            e.HasIndex(new[] { "UpdatedBy" }, "ix_payment_gateway_configurations_updated_by").HasDatabaseName("ix_payment_gateway_configurations_updated_by");
            e.HasOne(typeof(Elvorysa.Domain.Identity.User), null).WithMany().HasForeignKey("UpdatedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_payment_gateway_configurations_users_updated_by");
        });
    }
}
