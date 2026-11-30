using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;
[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261201000100_AddPushDevices")]
public sealed class AddPushDevices:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("""
        CREATE TABLE push_devices (
            id uuid PRIMARY KEY, user_id uuid NOT NULL, session_id uuid NOT NULL, generation uuid NOT NULL,
            token varchar(2048) NOT NULL, platform varchar(10) NOT NULL, registered_at timestamptz NOT NULL,
            last_seen_at timestamptz NOT NULL, CONSTRAINT ck_push_devices_platform CHECK(platform IN ('Android','iOS'))
        );
        CREATE UNIQUE INDEX ux_push_devices_token ON push_devices(token);
        CREATE INDEX ix_push_devices_user_session ON push_devices(user_id,session_id);
        CREATE TABLE push_deliveries (
            id uuid PRIMARY KEY, event_id uuid NOT NULL, device_id uuid NOT NULL, generation uuid NOT NULL,
            status varchar(20) NOT NULL, attempts integer NOT NULL, next_attempt_at timestamptz NOT NULL,
            lease_until timestamptz NULL, lease_id uuid NULL,
            CONSTRAINT ck_push_deliveries_status CHECK(status IN ('Pending','Sending','Retry','Accepted','Failed','Unknown','Skipped')),
            CONSTRAINT ck_push_deliveries_attempts CHECK(attempts >= 0)
        );
        CREATE UNIQUE INDEX ux_push_deliveries_event_device_generation ON push_deliveries(event_id,device_id,generation);
        CREATE INDEX ix_push_deliveries_status_next ON push_deliveries(status,next_attempt_at);
        """);
    protected override void Down(MigrationBuilder b)=>b.Sql("DROP TABLE push_deliveries; DROP TABLE push_devices;");
    protected override void BuildTargetModel(ModelBuilder b)=>PushSchemaModel.Build(b);
}
internal static class PushSchemaModel
{
    internal static void Build(ModelBuilder b){CancellationReviewSchemaModel.Build(b);Configure(b);}
    internal static void Configure(ModelBuilder b)
    {
        b.Entity("Elvorysa.Domain.Settings.PushDevice",e=>
        {
            e.ToTable("push_devices",t=>t.HasCheckConstraint("ck_push_devices_platform","platform IN ('Android','iOS')"));
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").ValueGeneratedNever();
            e.Property<Guid>("UserId").HasColumnName("user_id").HasColumnType("uuid");
            e.Property<Guid>("SessionId").HasColumnName("session_id").HasColumnType("uuid");
            e.Property<Guid>("Generation").HasColumnName("generation").HasColumnType("uuid");
            e.Property<string>("Token").HasColumnName("token").HasColumnType("character varying(2048)").HasMaxLength(2048).IsRequired();
            e.Property<string>("Platform").HasColumnName("platform").HasColumnType("character varying(10)").HasMaxLength(10).IsRequired();
            e.Property<DateTimeOffset>("RegisteredAt").HasColumnName("registered_at").HasColumnType("timestamp with time zone");
            e.Property<DateTimeOffset>("LastSeenAt").HasColumnName("last_seen_at").HasColumnType("timestamp with time zone");
            e.HasKey("Id").HasName("pk_push_devices");
            e.HasIndex("Token").IsUnique().HasDatabaseName("ux_push_devices_token");
            e.HasIndex("UserId","SessionId").HasDatabaseName("ix_push_devices_user_session");
        });
        b.Entity("Elvorysa.Domain.Settings.PushDelivery",e=>
        {
            e.ToTable("push_deliveries",t=>
            {
                t.HasCheckConstraint("ck_push_deliveries_status","status IN ('Pending','Sending','Retry','Accepted','Failed','Unknown','Skipped')");
                t.HasCheckConstraint("ck_push_deliveries_attempts","attempts >= 0");
            });
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").ValueGeneratedNever();
            e.Property<Guid>("EventId").HasColumnName("event_id").HasColumnType("uuid");
            e.Property<Guid>("DeviceId").HasColumnName("device_id").HasColumnType("uuid");
            e.Property<Guid>("Generation").HasColumnName("generation").HasColumnType("uuid");
            e.Property<string>("Status").HasColumnName("status").HasColumnType("character varying(20)").HasMaxLength(20).IsRequired();
            e.Property<int>("Attempts").HasColumnName("attempts").HasColumnType("integer");
            e.Property<DateTimeOffset>("NextAttemptAt").HasColumnName("next_attempt_at").HasColumnType("timestamp with time zone");
            e.Property<DateTimeOffset?>("LeaseUntil").HasColumnName("lease_until").HasColumnType("timestamp with time zone");
            e.Property<Guid?>("LeaseId").HasColumnName("lease_id").HasColumnType("uuid");
            e.HasKey("Id").HasName("pk_push_deliveries");
            e.HasIndex("EventId","DeviceId","Generation").IsUnique().HasDatabaseName("ux_push_deliveries_event_device_generation");
            e.HasIndex("Status","NextAttemptAt").HasDatabaseName("ix_push_deliveries_status_next");
        });
    }
}
