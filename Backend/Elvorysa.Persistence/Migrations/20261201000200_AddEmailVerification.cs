using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;
[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261201000200_AddEmailVerification")]
public sealed class AddEmailVerification:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("""
        ALTER TABLE users ADD COLUMN email_verification_hash varchar(64) NULL,
          ADD COLUMN email_verification_sent_at timestamptz NULL,
          ADD COLUMN email_verification_expires_at timestamptz NULL;
        """);
    protected override void Down(MigrationBuilder b)=>b.Sql("""
        ALTER TABLE users DROP COLUMN email_verification_hash,
          DROP COLUMN email_verification_sent_at,DROP COLUMN email_verification_expires_at;
        """);
    protected override void BuildTargetModel(ModelBuilder b)=>EmailVerificationSchemaModel.Build(b);
}
internal static class EmailVerificationSchemaModel
{
    internal static void Build(ModelBuilder b){WebhookRetrySchemaModel.Build(b);Configure(b);}
    internal static void Configure(ModelBuilder b)=>b.Entity("Elvorysa.Domain.Identity.User",e=>
    {
        e.Property<string>("EmailVerificationHash").HasColumnName("email_verification_hash").HasColumnType("character varying(64)").HasMaxLength(64);
        e.Property<DateTimeOffset?>("EmailVerificationSentAt").HasColumnName("email_verification_sent_at").HasColumnType("timestamp with time zone");
        e.Property<DateTimeOffset?>("EmailVerificationExpiresAt").HasColumnName("email_verification_expires_at").HasColumnType("timestamp with time zone");
    });
}
