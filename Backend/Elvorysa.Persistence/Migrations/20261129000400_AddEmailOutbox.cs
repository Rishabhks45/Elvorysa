using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;
[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261129000400_AddEmailOutbox")]
public sealed class AddEmailOutbox:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("""
        ALTER TABLE users ADD COLUMN cart_reminder_opt_in_at timestamptz NULL;
        CREATE TABLE email_outbox (
            id uuid PRIMARY KEY, event_key varchar(160) NOT NULL, code varchar(100) NOT NULL,
            user_id uuid NOT NULL, order_id uuid NULL, cart_id uuid NULL, payload_json jsonb NOT NULL,
            created_at timestamptz NOT NULL, next_attempt_at timestamptz NOT NULL,
            lease_until timestamptz NULL, lease_id uuid NULL, attempts integer NOT NULL,
            status varchar(20) NOT NULL, last_result varchar(100) NULL, completed_at timestamptz NULL,
            CONSTRAINT ck_email_outbox_status CHECK(status IN ('Pending','Sending','Retry','Accepted','Failed','Unknown','Skipped')),
            CONSTRAINT ck_email_outbox_attempts CHECK(attempts >= 0)
        );
        CREATE UNIQUE INDEX ux_email_outbox_event_key ON email_outbox(event_key);
        CREATE INDEX ix_email_outbox_status_next ON email_outbox(status,next_attempt_at);
        """);
    protected override void Down(MigrationBuilder b)=>b.Sql("""
        DROP TABLE email_outbox;
        ALTER TABLE users DROP COLUMN cart_reminder_opt_in_at;
        """);
    protected override void BuildTargetModel(ModelBuilder b)=>EmailNotificationSchemaModel.Build(b);
}
internal static class EmailNotificationSchemaModel
{
    internal static void Build(ModelBuilder b){GstInvoiceSchemaModel.Build(b);Configure(b);}
    internal static void Configure(ModelBuilder b)
    {
        b.Entity("Elvorysa.Domain.Identity.User").Property<DateTimeOffset?>("CartReminderOptInAt").HasColumnName("cart_reminder_opt_in_at").HasColumnType("timestamp with time zone");
        b.Entity("Elvorysa.Domain.Settings.EmailOutbox",e=>
        {
            e.ToTable("email_outbox",t=>
            {
                t.HasCheckConstraint("ck_email_outbox_status","status IN ('Pending','Sending','Retry','Accepted','Failed','Unknown','Skipped')");
                t.HasCheckConstraint("ck_email_outbox_attempts","attempts >= 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").ValueGeneratedNever();
            e.Property<string>("EventKey").HasColumnName("event_key").HasColumnType("character varying(160)").HasMaxLength(160).IsRequired();
            e.Property<string>("Code").HasColumnName("code").HasColumnType("character varying(100)").HasMaxLength(100).IsRequired();
            e.Property<Guid>("UserId").HasColumnName("user_id").HasColumnType("uuid");
            e.Property<Guid?>("OrderId").HasColumnName("order_id").HasColumnType("uuid");
            e.Property<Guid?>("CartId").HasColumnName("cart_id").HasColumnType("uuid");
            e.Property<string>("PayloadJson").HasColumnName("payload_json").HasColumnType("jsonb").IsRequired();
            e.Property<DateTimeOffset>("CreatedAt").HasColumnName("created_at").HasColumnType("timestamp with time zone");
            e.Property<DateTimeOffset>("NextAttemptAt").HasColumnName("next_attempt_at").HasColumnType("timestamp with time zone");
            e.Property<DateTimeOffset?>("LeaseUntil").HasColumnName("lease_until").HasColumnType("timestamp with time zone");
            e.Property<Guid?>("LeaseId").HasColumnName("lease_id").HasColumnType("uuid");
            e.Property<int>("Attempts").HasColumnName("attempts").HasColumnType("integer");
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(20)").HasMaxLength(20).IsRequired();
            e.Property<string>("LastResult").HasColumnName("last_result").HasColumnType("character varying(100)").HasMaxLength(100);
            e.Property<DateTimeOffset?>("CompletedAt").HasColumnName("completed_at").HasColumnType("timestamp with time zone");
            e.HasKey("Id").HasName("pk_email_outbox");
            e.HasIndex("EventKey").IsUnique().HasDatabaseName("ux_email_outbox_event_key");
            e.HasIndex("Status","NextAttemptAt").HasDatabaseName("ix_email_outbox_status_next");
        });
    }
}
