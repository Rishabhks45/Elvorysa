using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Persistence;
internal static class WebhookModel
{
    internal static void Configure(ModelBuilder b)
    {
        b.Entity(typeof(Elvorysa.Domain.Settings.PaymentGatewayConfiguration), e =>
        {
            e.Property("PreviousWebhookSecretEncrypted").HasColumnName("previous_webhook_secret_encrypted").HasColumnType("text");
            e.Property("PreviousWebhookSecretExpiresAt").HasColumnName("previous_webhook_secret_expires_at").HasColumnType("timestamp with time zone");
            e.Property("WebhookAccountId").HasColumnName("webhook_account_id").HasColumnType("character varying(100)").HasMaxLength(100);
        });
        b.Entity(typeof(Elvorysa.Domain.Fulfillment.PaymentWebhookEvent), e =>
        {
            e.ToTable("payment_webhook_events", t =>
            {
                t.HasCheckConstraint("ck_payment_webhook_events_provider", "provider = 'Razorpay'");
                t.HasCheckConstraint("ck_payment_webhook_events_mode", "mode IN ('Test','Live')");
                t.HasCheckConstraint("ck_payment_webhook_events_status", "status IN ('Pending','Ignored','Processed','Failed')");
                t.HasCheckConstraint("ck_payment_webhook_events_amount", "amount_minor IS NULL OR amount_minor >= 0");
            });
            e.Property("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property("Provider").HasColumnName("provider").HasColumnType("character varying(30)").IsRequired().HasMaxLength(30);
            e.Property("Mode").HasColumnName("mode").HasColumnType("character varying(10)").IsRequired().HasMaxLength(10);
            e.Property("EventId").HasColumnName("event_id").HasColumnType("character varying(200)").IsRequired().HasMaxLength(200);
            e.Property("EventType").HasColumnName("event_type").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property("PayloadHash").HasColumnName("payload_hash").HasColumnType("character varying(64)").IsRequired().HasMaxLength(64);
            e.Property("AccountId").HasColumnName("account_id").HasColumnType("character varying(100)").HasMaxLength(100);
            e.Property("GatewayOrderId").HasColumnName("gateway_order_id").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property("GatewayPaymentId").HasColumnName("gateway_payment_id").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property("GatewayRefundId").HasColumnName("gateway_refund_id").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property("AmountMinor").HasColumnName("amount_minor").HasColumnType("bigint");
            e.Property("Currency").HasColumnName("currency").HasColumnType("character varying(3)").HasMaxLength(3);
            e.Property("EntityStatus").HasColumnName("entity_status").HasColumnType("character varying(50)").HasMaxLength(50);
            e.Property("ProviderCreatedAt").HasColumnName("provider_created_at").HasColumnType("timestamp with time zone");
            e.Property("ReceivedAt").HasColumnName("received_at").HasColumnType("timestamp with time zone").IsRequired();
            e.Property("Status").HasColumnName("status").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.Property("ProcessedAt").HasColumnName("processed_at").HasColumnType("timestamp with time zone");
            e.HasKey("Id").HasName("pk_payment_webhook_events");
            e.HasIndex(new[] { "Provider", "Mode", "EventId" }, "ux_payment_webhook_events_mode_event_id").HasDatabaseName("ux_payment_webhook_events_mode_event_id").IsUnique();
            e.HasIndex(new[] { "Provider", "Mode", "PayloadHash" }, "ux_payment_webhook_events_mode_payload_hash").HasDatabaseName("ux_payment_webhook_events_mode_payload_hash").IsUnique();
            e.HasIndex(new[] { "Status", "ReceivedAt" }, "ix_payment_webhook_events_status_received_at").HasDatabaseName("ix_payment_webhook_events_status_received_at");
            e.HasIndex(new[] { "GatewayPaymentId" }, "ix_payment_webhook_events_gateway_payment_id").HasDatabaseName("ix_payment_webhook_events_gateway_payment_id");
            e.HasIndex(new[] { "GatewayOrderId" }, "ix_payment_webhook_events_gateway_order_id").HasDatabaseName("ix_payment_webhook_events_gateway_order_id");
            e.HasIndex(new[] { "GatewayRefundId" }, "ix_payment_webhook_events_gateway_refund_id").HasDatabaseName("ix_payment_webhook_events_gateway_refund_id");
        });
    }
}
