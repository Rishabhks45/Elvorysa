using Elvorysa.Contracts;
using Elvorysa.Application.Payments;
using MediatR;

namespace Elvorysa.Application.Finance;

public sealed class GstInvoiceOptions
{
    public bool Enabled {get;set;}
    /// <summary>Opt-in cutoff for automatic issuance. Earlier payments remain manual.</summary>
    public DateTimeOffset? AutoIssueFromUtc { get; set; }
    public bool MixedTenderEnabled {get;set;}
    public bool CreditNotesEnabled {get;set;}
    public string? CreditNotePrefix {get;set;}
    public string? PdfLicense {get;set;}
}
public interface IGstInvoicePdfRenderer
{
    byte[] Render(GstInvoiceDocument doc);
}
public interface IGstInvoices
{
    Task<GstInvoiceDocument> Issue(Guid orderId,Guid actor,CancellationToken ct);
    Task<Guid[]> FindAutoIssueCandidates(int offset, int count, CancellationToken ct);
    Task<GstInvoiceDocument> AutoIssue(Guid orderId, CancellationToken ct);
    Task<GstInvoiceDocument> Get(Guid orderId,Guid? customer,CancellationToken ct);
    Task<GstInvoicePdf> Pdf(Guid orderId,Guid? customer,CancellationToken ct);
    Task<GstCreditPreview[]> CreditPreviews(Guid orderId,CancellationToken ct);
    Task<GstInvoiceDocument> IssueCredit(Guid orderId,Guid refundId,Guid actor,CancellationToken ct);
    Task<GstInvoiceDocument[]> IssuedCredits(Guid orderId,Guid? customer,CancellationToken ct);
    Task<GstInvoicePdf> CreditPdf(Guid orderId,Guid refundId,Guid? customer,CancellationToken ct);
}
public sealed record IssueGstInvoiceCommand(Guid OrderId,Guid Actor):IRequest<GstInvoiceDocument>;
public sealed record AutoIssueGstInvoiceCommand(Guid OrderId):IRequest<GstInvoiceDocument>;
public sealed record AutoIssueGstInvoiceCandidatesQuery(int Offset,int Count):IRequest<Guid[]>;
public sealed record GstInvoiceQuery(Guid OrderId,Guid? Customer):IRequest<GstInvoiceDocument>;
public sealed record GstInvoicePdfQuery(Guid OrderId,Guid? Customer):IRequest<GstInvoicePdf>;
public sealed record IssueGstCreditCommand(Guid OrderId,Guid RefundId,Guid Actor):IRequest<GstInvoiceDocument>;
public sealed record GstIssuedCreditsQuery(Guid OrderId,Guid? Customer):IRequest<GstInvoiceDocument[]>;
public sealed record GstCreditPdfQuery(Guid OrderId,Guid RefundId,Guid? Customer):IRequest<GstInvoicePdf>;
public sealed record GstCreditPreviewsQuery(Guid OrderId):IRequest<GstCreditPreview[]>;
public sealed class GstInvoiceHandlers(IGstInvoices service):
    IRequestHandler<AutoIssueGstInvoiceCommand,GstInvoiceDocument>,IRequestHandler<AutoIssueGstInvoiceCandidatesQuery,Guid[]>,
    IRequestHandler<IssueGstInvoiceCommand,GstInvoiceDocument>,IRequestHandler<GstInvoiceQuery,GstInvoiceDocument>,
    IRequestHandler<GstInvoicePdfQuery,GstInvoicePdf>,IRequestHandler<GstCreditPreviewsQuery,GstCreditPreview[]>,
    IRequestHandler<IssueGstCreditCommand,GstInvoiceDocument>,IRequestHandler<GstIssuedCreditsQuery,GstInvoiceDocument[]>,IRequestHandler<GstCreditPdfQuery,GstInvoicePdf>
{
    public Task<GstInvoiceDocument> Handle(IssueGstInvoiceCommand x,CancellationToken ct)=>service.Issue(x.OrderId,x.Actor,ct);
    public Task<GstInvoiceDocument> Handle(AutoIssueGstInvoiceCommand x,CancellationToken ct)=>service.AutoIssue(x.OrderId,ct);
    public Task<Guid[]> Handle(AutoIssueGstInvoiceCandidatesQuery x,CancellationToken ct)=>service.FindAutoIssueCandidates(x.Offset,x.Count,ct);
    public Task<GstInvoiceDocument> Handle(GstInvoiceQuery x,CancellationToken ct)=>service.Get(x.OrderId,x.Customer,ct);
    public Task<GstInvoicePdf> Handle(GstInvoicePdfQuery x,CancellationToken ct)=>service.Pdf(x.OrderId,x.Customer,ct);
    public Task<GstInvoiceDocument> Handle(IssueGstCreditCommand x,CancellationToken ct)=>service.IssueCredit(x.OrderId,x.RefundId,x.Actor,ct);
    public Task<GstInvoiceDocument[]> Handle(GstIssuedCreditsQuery x,CancellationToken ct)=>service.IssuedCredits(x.OrderId,x.Customer,ct);
    public Task<GstInvoicePdf> Handle(GstCreditPdfQuery x,CancellationToken ct)=>service.CreditPdf(x.OrderId,x.RefundId,x.Customer,ct);
    public Task<GstCreditPreview[]> Handle(GstCreditPreviewsQuery x,CancellationToken ct)=>service.CreditPreviews(x.OrderId,ct);
}
public static class GstInvoiceRules
{
    public static string FinancialYear(DateOnly day)
    {
        var y=day.Month>=4?day.Year:day.Year-1;
        return (y%100).ToString("D2",System.Globalization.CultureInfo.InvariantCulture)+((y+1)%100).ToString("D2",System.Globalization.CultureInfo.InvariantCulture);
    }
    public static string Number(string prefix,DateOnly day,int serial)
    {
        if(!System.Text.RegularExpressions.Regex.IsMatch(prefix,"^[A-Z0-9]{1,5}$")||serial is <1 or >99999)
            throw new GatewayConfigurationException("Invalid or exhausted invoice series.",409);
        return $"{prefix}/{FinancialYear(day)}/{serial:D5}";
    }
    public static decimal InclusiveShippingTax(decimal gross,decimal rate)
    {
        if(gross<0||decimal.Round(gross,2)!=gross||rate<=0||rate>100)
            throw new GatewayConfigurationException("Invalid inclusive shipping tax.",409);
        return CheckoutDiscountRules.Round(gross*rate/(100m+rate));
    }
    public static bool Hsn(string? value)=>value is {Length:8}&&value.All(char.IsAsciiDigit);
    // Ordinary states and Delhi/Puducherry/Jammu and Kashmir only for intrastate SGST.
    // Other union territories may require UTGST, which is outside this first version.
    private static readonly Dictionary<string,string> States=new(StringComparer.OrdinalIgnoreCase)
    {
        ["Jammu and Kashmir"]="01",["Himachal Pradesh"]="02",["Punjab"]="03",["Chandigarh"]="04",["Uttarakhand"]="05",["Haryana"]="06",["Delhi"]="07",["New Delhi"]="07",["Rajasthan"]="08",["Uttar Pradesh"]="09",["Bihar"]="10",["Sikkim"]="11",["Arunachal Pradesh"]="12",["Nagaland"]="13",["Manipur"]="14",["Mizoram"]="15",["Tripura"]="16",["Meghalaya"]="17",["Assam"]="18",["West Bengal"]="19",["Jharkhand"]="20",["Odisha"]="21",["Orissa"]="21",["Chhattisgarh"]="22",["Madhya Pradesh"]="23",["Gujarat"]="24",["Dadra and Nagar Haveli and Daman and Diu"]="26",["Maharashtra"]="27",["Karnataka"]="29",["Goa"]="30",["Lakshadweep"]="31",["Kerala"]="32",["Tamil Nadu"]="33",["Puducherry"]="34",["Andaman and Nicobar Islands"]="35",["Telangana"]="36",["Andhra Pradesh"]="37",["Ladakh"]="38"
    };
    public static string? StateCode(string? name)=>name is null?null:States.GetValueOrDefault(name.Trim());
    public static bool SupportedSeller(string code)=>States.Values.Contains(code)&&code is not ("04" or "26" or "31" or "35" or "38");
    public static (decimal Cgst,decimal Sgst,decimal Igst) Split(decimal tax,string seller,string buyer)
    {
        if(tax<0||decimal.Round(tax,2)!=tax||!SupportedSeller(seller)||!States.Values.Contains(buyer))
            throw new GatewayConfigurationException("Unsupported GST jurisdiction or amount.",409);
        if(seller!=buyer)return (0,0,tax);
        var central=decimal.Floor(tax*50m)/100m;
        return (central,tax-central,0);
    }
}
