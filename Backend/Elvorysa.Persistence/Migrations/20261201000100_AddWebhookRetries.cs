using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;

[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261201000100_AddWebhookRetries")]
public sealed class AddWebhookRetries:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("""
        ALTER TABLE payment_webhook_events ADD COLUMN attempt_count integer NOT NULL DEFAULT 0,
            ADD COLUMN next_attempt_at timestamptz NULL, ADD COLUMN last_error varchar(100) NULL;
        CREATE INDEX ix_webhook_retry_due ON payment_webhook_events(mode,status,next_attempt_at);
        """);
    protected override void Down(MigrationBuilder b)=>b.Sql("""
        DROP INDEX ix_webhook_retry_due;
        ALTER TABLE payment_webhook_events DROP COLUMN attempt_count, DROP COLUMN next_attempt_at, DROP COLUMN last_error;
        """);
    protected override void BuildTargetModel(ModelBuilder b)=>WebhookRetrySchemaModel.Build(b);
}
internal static class WebhookRetrySchemaModel
{
    internal static void Build(ModelBuilder b){CancellationReviewSchemaModel.Build(b);Configure(b);}
    internal static void Configure(ModelBuilder b)=>b.Entity("Elvorysa.Domain.Fulfillment.PaymentWebhookEvent",e=>
    {
        e.Property<int>("AttemptCount").HasColumnName("attempt_count").HasColumnType("integer").HasDefaultValue(0);
        e.Property<DateTimeOffset?>("NextAttemptAt").HasColumnName("next_attempt_at").HasColumnType("timestamp with time zone");
        e.Property<string>("LastError").HasColumnName("last_error").HasColumnType("character varying(100)").HasMaxLength(100);
        e.HasIndex(new[]{"Mode","Status","NextAttemptAt"},"ix_webhook_retry_due").HasDatabaseName("ix_webhook_retry_due");
    });
}
