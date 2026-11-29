using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
namespace Elvorysa.Persistence.Migrations;
[DbContext(typeof(ElvorysaDbContext))]
[Migration("20261129000900_AddGstCreditNotes")]
public sealed class AddGstCreditNotes:Migration
{
    protected override void Up(MigrationBuilder b)=>b.Sql("""
        CREATE TABLE gst_credit_notes (
            id uuid CONSTRAINT pk_gst_credit_notes PRIMARY KEY,
            invoice_id uuid NOT NULL CONSTRAINT fk_gst_credit_notes_invoice REFERENCES invoices(id) ON DELETE RESTRICT,
            refund_id uuid NOT NULL CONSTRAINT fk_gst_credit_notes_refund REFERENCES refunds(id) ON DELETE RESTRICT,
            issued_by uuid NOT NULL CONSTRAINT fk_gst_credit_notes_actor REFERENCES users(id) ON DELETE RESTRICT,
            number varchar(16) NOT NULL, issued_at timestamptz NOT NULL, total numeric(18,2) NOT NULL,
            document_json jsonb NOT NULL, CONSTRAINT ck_gst_credit_notes_total CHECK(total > 0)
        );
        CREATE UNIQUE INDEX ux_gst_credit_notes_refund ON gst_credit_notes(refund_id);
        CREATE UNIQUE INDEX ux_gst_credit_notes_number ON gst_credit_notes(number);
        CREATE INDEX ix_gst_credit_notes_invoice ON gst_credit_notes(invoice_id);
        CREATE INDEX ix_gst_credit_notes_actor ON gst_credit_notes(issued_by);
        """);
    protected override void Down(MigrationBuilder b)=>b.Sql("DROP TABLE gst_credit_notes;");
    protected override void BuildTargetModel(ModelBuilder b)=>CreditNoteSchemaModel.Build(b);
}
internal static class CreditNoteSchemaModel
{
    internal static void Build(ModelBuilder b){LoyaltyLotsSchemaModel.Build(b);Configure(b);}
    internal static void Configure(ModelBuilder b)
    {
        b.Entity("Elvorysa.Domain.Fulfillment.GstCreditNote",e=>
        {
            e.ToTable("gst_credit_notes",t=>t.HasCheckConstraint("ck_gst_credit_notes_total","total > 0"));
            e.Property<Guid>("Id").HasColumnName("id").HasColumnType("uuid").ValueGeneratedNever();
            e.Property<Guid>("InvoiceId").HasColumnName("invoice_id").HasColumnType("uuid");
            e.Property<Guid>("RefundId").HasColumnName("refund_id").HasColumnType("uuid");
            e.Property<Guid>("IssuedBy").HasColumnName("issued_by").HasColumnType("uuid");
            e.Property<string>("Number").HasColumnName("number").HasColumnType("character varying(16)").HasMaxLength(16).IsRequired();
            e.Property<DateTimeOffset>("IssuedAt").HasColumnName("issued_at").HasColumnType("timestamp with time zone");
            e.Property<decimal>("Total").HasColumnName("total").HasColumnType("numeric(18,2)").HasPrecision(18,2);
            e.Property<string>("DocumentJson").HasColumnName("document_json").HasColumnType("jsonb").IsRequired();
            e.HasKey("Id").HasName("pk_gst_credit_notes");
            e.HasIndex("RefundId").IsUnique().HasDatabaseName("ux_gst_credit_notes_refund");
            e.HasIndex("Number").IsUnique().HasDatabaseName("ux_gst_credit_notes_number");
            e.HasIndex("InvoiceId").HasDatabaseName("ix_gst_credit_notes_invoice");
            e.HasIndex("IssuedBy").HasDatabaseName("ix_gst_credit_notes_actor");
            e.HasOne("Elvorysa.Domain.Fulfillment.Invoice",null).WithMany(null).HasForeignKey("InvoiceId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_gst_credit_notes_invoice");
            e.HasOne("Elvorysa.Domain.Returns.Refund",null).WithMany(null).HasForeignKey("RefundId").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_gst_credit_notes_refund");
            e.HasOne("Elvorysa.Domain.Identity.User",null).WithMany(null).HasForeignKey("IssuedBy").OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_gst_credit_notes_actor");
        });
    }
}
