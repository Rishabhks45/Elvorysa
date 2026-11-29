namespace Elvorysa.Domain.Fulfillment;
public sealed class GstCreditNote
{
    public Guid Id {get;set;}=Guid.NewGuid();
    public Guid InvoiceId {get;set;}
    public Guid RefundId {get;set;}
    public Guid IssuedBy {get;set;}
    public string Number {get;set;}="";
    public DateTimeOffset IssuedAt {get;set;}
    public decimal Total {get;set;}
    public string DocumentJson {get;set;}="";
}
