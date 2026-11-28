using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;
[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261129000200_AddRazorpayWebhookInbox")]
public sealed class AddRazorpayWebhookInbox : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
ALTER TABLE payment_gateway_configurations
    ADD COLUMN previous_webhook_secret_encrypted text NULL,
    ADD COLUMN previous_webhook_secret_expires_at timestamp with time zone NULL,
    ADD COLUMN webhook_account_id character varying(100) NULL;
CREATE TABLE payment_webhook_events (
    id uuid NOT NULL,
    provider character varying(30) NOT NULL,
    mode character varying(10) NOT NULL,
    event_id character varying(200) NOT NULL,
    event_type character varying(100) NOT NULL,
    payload_hash character varying(64) NOT NULL,
    account_id character varying(100) NULL,
    gateway_order_id character varying(200) NULL,
    gateway_payment_id character varying(200) NULL,
    gateway_refund_id character varying(200) NULL,
    amount_minor bigint NULL,
    currency character varying(3) NULL,
    entity_status character varying(50) NULL,
    provider_created_at timestamp with time zone NULL,
    received_at timestamp with time zone NOT NULL,
    status character varying(20) NOT NULL,
    processed_at timestamp with time zone NULL,
    CONSTRAINT pk_payment_webhook_events PRIMARY KEY (id),
    CONSTRAINT ck_payment_webhook_events_provider CHECK (provider = 'Razorpay'),
    CONSTRAINT ck_payment_webhook_events_mode CHECK (mode IN ('Test','Live')),
    CONSTRAINT ck_payment_webhook_events_status CHECK (status IN ('Pending','Ignored','Processed','Failed')),
    CONSTRAINT ck_payment_webhook_events_amount CHECK (amount_minor IS NULL OR amount_minor >= 0)
);
CREATE UNIQUE INDEX ux_payment_webhook_events_mode_event_id ON payment_webhook_events(provider, mode, event_id);
CREATE UNIQUE INDEX ux_payment_webhook_events_mode_payload_hash ON payment_webhook_events(provider, mode, payload_hash);
CREATE INDEX ix_payment_webhook_events_status_received_at ON payment_webhook_events(status, received_at);
CREATE INDEX ix_payment_webhook_events_gateway_payment_id ON payment_webhook_events(gateway_payment_id);
CREATE INDEX ix_payment_webhook_events_gateway_order_id ON payment_webhook_events(gateway_order_id);
CREATE INDEX ix_payment_webhook_events_gateway_refund_id ON payment_webhook_events(gateway_refund_id);
""");
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
DROP TABLE payment_webhook_events;
ALTER TABLE payment_gateway_configurations
    DROP COLUMN previous_webhook_secret_encrypted,
    DROP COLUMN previous_webhook_secret_expires_at,
    DROP COLUMN webhook_account_id;
""");
    protected override void BuildTargetModel(ModelBuilder modelBuilder) => WebhookSchemaModel.Build(modelBuilder);
}
internal static class WebhookSchemaModel
{
    internal static void Build(ModelBuilder b)
    {
        PaymentGatewaySchemaModel.Build(b);
        b.Entity("Elvorysa.Domain.Settings.PaymentGatewayConfiguration", e =>
        {
            e.Property<string>("PreviousWebhookSecretEncrypted").HasColumnName("previous_webhook_secret_encrypted").HasColumnType("text");
            e.Property<DateTimeOffset?>("PreviousWebhookSecretExpiresAt").HasColumnName("previous_webhook_secret_expires_at").HasColumnType("timestamp with time zone");
            e.Property<string>("WebhookAccountId").HasColumnName("webhook_account_id").HasColumnType("character varying(100)").HasMaxLength(100);
        });
        b.Entity("Elvorysa.Domain.Fulfillment.PaymentWebhookEvent", e =>
        {
            e.ToTable("payment_webhook_events", t =>
            {
                t.HasCheckConstraint("ck_payment_webhook_events_provider", "provider = 'Razorpay'");
                t.HasCheckConstraint("ck_payment_webhook_events_mode", "mode IN ('Test','Live')");
                t.HasCheckConstraint("ck_payment_webhook_events_status", "status IN ('Pending','Ignored','Processed','Failed')");
                t.HasCheckConstraint("ck_payment_webhook_events_amount", "amount_minor IS NULL OR amount_minor >= 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").IsRequired().ValueGeneratedNever();
            e.Property<string>("Provider").HasColumnName("provider").HasColumnType("character varying(30)").IsRequired().HasMaxLength(30);
            e.Property<string>("Mode").HasColumnName("mode").HasColumnType("character varying(10)").IsRequired().HasMaxLength(10);
            e.Property<string>("EventId").HasColumnName("event_id").HasColumnType("character varying(200)").IsRequired().HasMaxLength(200);
            e.Property<string>("EventType").HasColumnName("event_type").HasColumnType("character varying(100)").IsRequired().HasMaxLength(100);
            e.Property<string>("PayloadHash").HasColumnName("payload_hash").HasColumnType("character varying(64)").IsRequired().HasMaxLength(64);
            e.Property<string>("AccountId").HasColumnName("account_id").HasColumnType("character varying(100)").HasMaxLength(100);
            e.Property<string>("GatewayOrderId").HasColumnName("gateway_order_id").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property<string>("GatewayPaymentId").HasColumnName("gateway_payment_id").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property<string>("GatewayRefundId").HasColumnName("gateway_refund_id").HasColumnType("character varying(200)").HasMaxLength(200);
            e.Property<long?>("AmountMinor").HasColumnName("amount_minor").HasColumnType("bigint");
            e.Property<string>("Currency").HasColumnName("currency").HasColumnType("character varying(3)").HasMaxLength(3);
            e.Property<string>("EntityStatus").HasColumnName("entity_status").HasColumnType("character varying(50)").HasMaxLength(50);
            e.Property<DateTimeOffset?>("ProviderCreatedAt").HasColumnName("provider_created_at").HasColumnType("timestamp with time zone");
            e.Property<DateTimeOffset>("ReceivedAt").HasColumnName("received_at").HasColumnType("timestamp with time zone").IsRequired();
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(20)").IsRequired().HasMaxLength(20);
            e.Property<DateTimeOffset?>("ProcessedAt").HasColumnName("processed_at").HasColumnType("timestamp with time zone");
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
