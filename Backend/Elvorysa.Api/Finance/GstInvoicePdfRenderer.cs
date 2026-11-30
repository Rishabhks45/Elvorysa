using Elvorysa.Application.Finance;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Elvorysa.Api.Finance;
public sealed class GstInvoicePdfRenderer(IOptions<GstInvoiceOptions> options):IGstInvoicePdfRenderer
{
    private static readonly object Gate=new();
    // Match Vargshala's Community default for eligible deployments.
    // Operators must choose Professional or Enterprise when required.
    internal static LicenseType ResolveLicense(string? configured)
    {
        if(string.IsNullOrWhiteSpace(configured))return LicenseType.Community;
        return configured.Trim().ToUpperInvariant() switch
        {
            "COMMUNITY"=>LicenseType.Community,
            "PROFESSIONAL"=>LicenseType.Professional,
            "ENTERPRISE"=>LicenseType.Enterprise,
            _=>throw new GatewayConfigurationException("Unsupported PDF license setting. Use Community, Professional or Enterprise as appropriate.",503)
        };
    }
    private static string Money(decimal amount)=>amount.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
    public byte[] RenderTestReceipt(TestPaymentReceipt r)
    {
        lock(Gate)
        {
            QuestPDF.Settings.License=ResolveLicense(options.Value.PdfLicense);
            return Document.Create(root=>root.Page(page=>
            {
                page.Size(PageSizes.A4);page.Margin(30);page.DefaultTextStyle(x=>x.FontSize(10));
                page.Header().Column(c=>
                {
                    c.Item().Text("ELVORYSA").FontSize(22).Bold().FontColor("#70202D");
                    c.Item().Text("TEST - NOT A TAX INVOICE").FontSize(18).Bold().FontColor("#B42318");
                    c.Item().Text("Simulated payment receipt | No real payment or tax invoice");
                    c.Item().Text("Order: "+r.OrderNumber+" | "+FinanceDates.IndiaDate(r.PaidAt).ToString("dd MMM yyyy"));
                    c.Item().Text("Test payment reference: "+r.PaymentReference);
                });
                page.Content().PaddingVertical(12).Column(c=>
                {
                    c.Spacing(8);
                    c.Item().Table(t=>
                    {
                        t.ColumnsDefinition(cols=>{cols.RelativeColumn(3);cols.RelativeColumn();cols.RelativeColumn();cols.RelativeColumn();});
                        t.Header(h=>{foreach(var label in new[]{"Product / SKU","Qty","Unit price","Total"})h.Cell().Background("#70202D").Padding(5).Text(label).FontColor(Colors.White).Bold();});
                        foreach(var line in r.Items)
                        {
                            t.Cell().Padding(4).Text(line.Name+" / "+line.Sku);
                            t.Cell().Padding(4).Text(line.Quantity.ToString());
                            t.Cell().Padding(4).Text(Money(line.UnitPrice));
                            t.Cell().Padding(4).Text(Money(line.Total));
                        }
                    });
                    c.Item().Text("Subtotal INR "+Money(r.Subtotal));
                    c.Item().Text("Discount INR "+Money(r.Discount));
                    c.Item().Text("Order tax calculation INR "+Money(r.Tax));
                    c.Item().Text("Shipping INR "+Money(r.Shipping));
                    c.Item().Text("Credits INR "+Money(r.Wallet+r.GiftCard+r.Loyalty));
                    c.Item().Text("Simulated payment INR "+Money(r.PaidAmount)).Bold().FontSize(15);
                    c.Item().Text("For testing only. Not valid for tax reporting, accounting or input tax credit.");
                });
                page.Footer().AlignCenter().Text("TEST - NOT A TAX INVOICE");
            })).GeneratePdf();
        }
    }
    public byte[] Render(GstInvoiceDocument d)
    {
        lock(Gate)
        {
            QuestPDF.Settings.License=ResolveLicense(options.Value.PdfLicense);
            QuestPDF.Settings.ThrowOnMissingTextGlyphs=true;
            return Document.Create(root=>root.Page(page=>
            {
                page.Size(PageSizes.A4);page.Margin(30);
                page.DefaultTextStyle(x=>x.FontSize(9));
                page.Header().Column(c=>
                {
                    c.Item().Text(d.Seller.TradeName).FontSize(20).Bold().FontColor("#70202D");
                    c.Item().Text(d.OriginalInvoiceNumber is null?"TAX INVOICE · INR":"CREDIT NOTE · INR").FontSize(14).Bold();
                    c.Item().Text((d.OriginalInvoiceNumber is null?"Invoice ":"Credit note ")+d.Number+" | "+FinanceDates.IndiaDate(d.IssuedAt).ToString("dd MMM yyyy"));
                    c.Item().Text("Order "+d.Data.OrderNumber);
                    if(d.OriginalInvoiceNumber is not null){c.Item().Text("Original invoice "+d.OriginalInvoiceNumber+" | "+d.OriginalInvoiceDate?.ToString("dd MMM yyyy"));c.Item().Text("Reason: Returned merchandise");}
                });
                page.Content().PaddingVertical(12).Column(c=>
                {
                    c.Spacing(9);
                    c.Item().Row(r=>
                    {
                        r.RelativeItem().Column(s=>
                        {
                            s.Item().Text("Supplier").Bold();
                            s.Item().Text(d.Seller.LegalName);
                            s.Item().Text(d.Seller.Address);
                            s.Item().Text(d.Seller.City+" · "+d.Seller.PostalCode+" · State "+d.Seller.StateCode);
                            s.Item().Text("GSTIN: "+d.Seller.Gstin);
                        });
                        r.RelativeItem().Column(b=>
                        {
                            b.Item().Text("Buyer / delivery address (B2C)").Bold();
                            b.Item().Text(d.Buyer.Name);
                            b.Item().Text(d.Buyer.Address);
                            b.Item().Text(d.Buyer.City+", "+d.Buyer.State+" "+d.Buyer.PostalCode);
                            b.Item().Text("Place of supply: "+d.Buyer.State+" ("+d.Buyer.StateCode+")");
                        });
                    });
                    c.Item().Text("Reverse charge: No · Quantity unit: NOS");
                    c.Item().Table(t=>
                    {
                        t.ColumnsDefinition(cols=>{cols.RelativeColumn(3);cols.RelativeColumn(1.2f);cols.RelativeColumn(1);cols.RelativeColumn(1.2f);cols.RelativeColumn(1.2f);cols.RelativeColumn(1.2f);});
                        t.Header(h=>{foreach(var label in new[]{"Product / SKU / HSN","Qty","Rate","Discount","Taxable","Total"})h.Cell().Background("#70202D").Padding(5).Text(label).FontColor(Colors.White).Bold();});
                        foreach(var l in d.Data.Lines)
                        {
                            t.Cell().BorderBottom(0.5f).Padding(4).Text(l.Name+"\n"+l.Sku+" / "+l.Hsn);
                            t.Cell().Padding(4).Text(l.Quantity.ToString());
                            t.Cell().Padding(4).Text(Money(l.UnitPrice));
                            t.Cell().Padding(4).Text(Money(l.Discount));
                            t.Cell().Padding(4).Text(Money(l.Taxable));
                            t.Cell().Padding(4).Text(Money(l.Total));
                        }
                    });
                    c.Item().Text("GST breakdown by HSN and rate").Bold();
                    c.Item().Table(t=>
                    {
                        t.ColumnsDefinition(cols=>{for(int i=0;i<6;i++)cols.RelativeColumn();});
                        t.Header(h=>{foreach(var label in new[]{"HSN","GST rate","Taxable","CGST","SGST","IGST"})h.Cell().Background("#EEE6E0").Padding(5).Text(label).Bold();});
                        foreach(var g in d.Data.Lines.GroupBy(x=>new{x.Hsn,x.Rate}))
                        {
                            foreach(var value in new[]{g.Key.Hsn,Money(g.Key.Rate)+"%",Money(g.Sum(x=>x.Taxable)),Money(g.Sum(x=>x.Cgst)),Money(g.Sum(x=>x.Sgst)),Money(g.Sum(x=>x.Igst))})
                                t.Cell().Padding(4).Text(value);
                        }
                    });
                    c.Item().AlignRight().Column(s=>
                    {
                        s.Item().Text("Subtotal: "+Money(d.Data.Subtotal));
                        s.Item().Text("Discount: "+Money(d.Data.Discount));
                        if(d.Data.ShippingGross>0)s.Item().Text("Delivery (including GST): "+Money(d.Data.ShippingGross));
                        s.Item().Text("Taxable: "+Money(d.Data.Taxable));
                        s.Item().Text("CGST: "+Money(d.Data.Cgst)+" · SGST: "+Money(d.Data.Sgst)+" · IGST: "+Money(d.Data.Igst));
                        s.Item().Text("Total INR "+Money(d.Data.Total)).FontSize(15).Bold();
                        if(d.Data.GatewayPaid.HasValue){s.Item().Text("Online payment: "+Money(d.Data.GatewayPaid.Value));s.Item().Text("Wallet credit: "+Money(d.Data.WalletPaid));s.Item().Text("Gift card credit: "+Money(d.Data.GiftCardPaid));s.Item().Text("Loyalty credit: "+Money(d.Data.LoyaltyPaid));}
                    });
                    c.Item().PaddingTop(12).Text("Authorised supplier signature: __________________");
                });
                page.Footer().AlignCenter().Text(t=>{t.Span(d.Number+" · Page ");t.CurrentPageNumber();t.Span(" / ");t.TotalPages();});
            })).GeneratePdf();
        }
    }
}
