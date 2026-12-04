using System.Globalization;
using Elvorysa.Application.Finance;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Elvorysa.Api.Finance;

public sealed class GstInvoicePdfRenderer(IOptions<GstInvoiceOptions> options) : IGstInvoicePdfRenderer
{
    // Storefront palette and linked wordmark; white page for economical printing.
    private const string Wine = "#70202D";
    private const string Ink = "#302522";
    private const string Muted = "#65534B";
    private const string Linen = "#F6EFEB";
    private const string Line = "#E9E2DF";
    private static readonly object Gate = new();
    private static readonly Lazy<string> Logo = new(() =>
    {
        using var stream = typeof(GstInvoicePdfRenderer).Assembly
            .GetManifestResourceStream("Elvorysa.Api.Finance.BrandLogo.svg")
            ?? throw new InvalidOperationException("Invoice brand asset is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    });

    private static string Money(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);

    public byte[] Render(GstInvoiceDocument document)
    {
        lock (Gate)
        {
            // Require the operator to explicitly select a license they are entitled to use.
            QuestPDF.Settings.License = options.Value.PdfLicense switch
            {
                "Community" => LicenseType.Community,
                "Professional" => LicenseType.Professional,
                "Enterprise" => LicenseType.Enterprise,
                _ => throw new GatewayConfigurationException("Configure the appropriate PDF library license before generating invoices.", 503)
            };
            QuestPDF.Settings.ThrowOnMissingTextGlyphs = true;
            return Document.Create(root => root.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.DefaultTextStyle(style => style.FontSize(9).FontColor(Ink));
                page.Header().Element(container => Header(container, document));
                page.Content().PaddingVertical(16).Column(content =>
                {
                    content.Spacing(12);
                    content.Item().Element(container => Parties(container, document));
                    content.Item().Text("Reverse charge: No · Quantity unit: NOS").FontColor(Muted);
                    content.Item().Element(container => LineItems(container, document.Data));
                    content.Item().Text("GST breakdown by HSN and rate").Bold().FontColor(Wine);
                    content.Item().Element(container => TaxBreakdown(container, document.Data));
                    content.Item().Element(container => Totals(container, document.Data));
                    content.Item().PaddingTop(8).Text("Authorised supplier signature: __________________");
                });
                page.Footer().BorderTop(1).BorderColor(Line).PaddingTop(8).AlignCenter().Text(footer =>
                {
                    footer.DefaultTextStyle(style => style.FontSize(8).FontColor(Muted));
                    footer.Span(document.Number + " · Page ");
                    footer.CurrentPageNumber();
                    footer.Span(" / ");
                    footer.TotalPages();
                });
            })).GeneratePdf();
        }
    }

    private static void Header(IContainer container, GstInvoiceDocument document)
    {
        var credit = document.OriginalInvoiceNumber is not null;
        var title = credit ? "Credit note" : "Tax invoice";
        container.BorderBottom(2).BorderColor(Wine).PaddingBottom(12).Row(row =>
        {
            row.Spacing(18);
            row.RelativeItem().Column(brand =>
            {
                brand.Item().Width(150).Svg(Logo.Value);
                brand.Item().PaddingTop(3).Text(document.Seller.TradeName).FontColor(Muted);
            });
            row.RelativeItem(1.4f).AlignRight().Column(info =>
            {
                info.Spacing(3);
                info.Item().AlignRight().Text(title).FontSize(21).Bold().FontColor(Wine);
                info.Item().AlignRight().Text(document.Number + " · INR").Bold();
                info.Item().AlignRight().Text(FinanceDates.IndiaDate(document.IssuedAt).ToString("dd MMM yyyy"));
                info.Item().AlignRight().Text("Order " + document.Data.OrderNumber).FontColor(Muted);
                if (credit)
                {
                    info.Item().AlignRight().Text("Original invoice " + document.OriginalInvoiceNumber + " | " + document.OriginalInvoiceDate?.ToString("dd MMM yyyy"));
                    info.Item().AlignRight().Text("Reason: Returned merchandise");
                }
            });
        });
    }

    private static IContainer Card(IContainer container) =>
        container.Background(Linen).Border(1).BorderColor(Line).Padding(10);

    private static void Parties(IContainer container, GstInvoiceDocument document)
    {
        container.Row(row =>
        {
            row.Spacing(10);
            row.RelativeItem().Element(Card).Column(supplier =>
            {
                supplier.Spacing(3);
                supplier.Item().Text("Supplier").Bold().FontColor(Wine);
                supplier.Item().Text(document.Seller.LegalName).Bold();
                supplier.Item().Text(document.Seller.Address);
                supplier.Item().Text(document.Seller.City + " · " + document.Seller.PostalCode + " · State " + document.Seller.StateCode);
                supplier.Item().Text("GSTIN: " + document.Seller.Gstin);
            });
            row.RelativeItem().Element(Card).Column(buyer =>
            {
                buyer.Spacing(3);
                buyer.Item().Text("Buyer / delivery address (B2C)").Bold().FontColor(Wine);
                buyer.Item().Text(document.Buyer.Name).Bold();
                buyer.Item().Text(document.Buyer.Address);
                buyer.Item().Text(document.Buyer.City + ", " + document.Buyer.State + " " + document.Buyer.PostalCode);
                buyer.Item().Text("Place of supply: " + document.Buyer.State + " (" + document.Buyer.StateCode + ")");
            });
        });
    }

    private static IContainer Cell(IContainer container) =>
        container.BorderBottom(0.5f).BorderColor(Line).PaddingVertical(6).PaddingHorizontal(5);

    private static void LineItems(IContainer container, GstInvoiceData data)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(3.1f);
                columns.RelativeColumn(0.7f);
                columns.RelativeColumn();
                columns.RelativeColumn(1.1f);
                columns.RelativeColumn(1.1f);
                columns.RelativeColumn(1.15f);
            });
            table.Header(header =>
            {
                header.Cell().Background(Wine).Padding(6).Text("Product / SKU / HSN").FontColor(Colors.White).Bold();
                foreach (var title in new[] { "Qty", "Rate", "Discount", "Taxable", "Total" })
                    header.Cell().Background(Wine).Padding(6).AlignRight().Text(title).FontColor(Colors.White).Bold();
            });
            foreach (var line in data.Lines)
            {
                table.Cell().Element(Cell).Column(item =>
                {
                    item.Item().Text(line.Name).SemiBold();
                    item.Item().Text(line.Sku + " / " + line.Hsn).FontSize(8).FontColor(Muted);
                });
                foreach (var value in new[] { line.Quantity.ToString(CultureInfo.InvariantCulture), Money(line.UnitPrice), Money(line.Discount), Money(line.Taxable), Money(line.Total) })
                    table.Cell().Element(Cell).AlignRight().Text(value);
            }
        });
    }

    private static void TaxBreakdown(IContainer container, GstInvoiceData data)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns => { for (var i = 0; i < 6; i++) columns.RelativeColumn(); });
            table.Header(header =>
            {
                header.Cell().Background(Linen).Padding(5).Text("HSN").FontColor(Wine).Bold();
                foreach (var title in new[] { "GST rate", "Taxable", "CGST", "SGST", "IGST" })
                    header.Cell().Background(Linen).Padding(5).AlignRight().Text(title).FontColor(Wine).Bold();
            });
            foreach (var group in data.Lines.GroupBy(line => new { line.Hsn, line.Rate }))
            {
                table.Cell().Element(Cell).Text(group.Key.Hsn);
                foreach (var value in new[] { Money(group.Key.Rate) + "%", Money(group.Sum(x => x.Taxable)), Money(group.Sum(x => x.Cgst)), Money(group.Sum(x => x.Sgst)), Money(group.Sum(x => x.Igst)) })
                    table.Cell().Element(Cell).AlignRight().Text(value);
            }
        });
    }

    private static void Totals(IContainer container, GstInvoiceData data)
    {
        container.AlignRight().Width(245).Element(Card).Column(totals =>
        {
            totals.Spacing(3);
            Amount(totals, "Subtotal", data.Subtotal);
            Amount(totals, "Discount", data.Discount);
            if (data.ShippingGross > 0) Amount(totals, "Delivery (including GST)", data.ShippingGross);
            Amount(totals, "Taxable", data.Taxable);
            Amount(totals, "CGST", data.Cgst);
            Amount(totals, "SGST", data.Sgst);
            Amount(totals, "IGST", data.Igst);
            totals.Item().BorderTop(1).BorderColor(Line).PaddingTop(5)
                .Text("Total INR " + Money(data.Total)).FontSize(15).Bold().FontColor(Wine);
            if (data.GatewayPaid.HasValue)
            {
                Amount(totals, "Online payment", data.GatewayPaid.Value);
                Amount(totals, "Wallet credit", data.WalletPaid);
                Amount(totals, "Gift card credit", data.GiftCardPaid);
                Amount(totals, "Loyalty credit", data.LoyaltyPaid);
            }
        });
    }

    private static void Amount(ColumnDescriptor column, string label, decimal value)
    {
        column.Item().Row(row =>
        {
            row.RelativeItem().Text(label);
            row.RelativeItem().AlignRight().Text(Money(value));
        });
    }
}
