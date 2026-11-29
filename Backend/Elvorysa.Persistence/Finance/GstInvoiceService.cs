using System.Text.Json;
using Elvorysa.Application.Finance;
using Elvorysa.Application.Settings;
using Elvorysa.Application.Payments;
using Elvorysa.Contracts;
using Elvorysa.Domain.Fulfillment;
using Elvorysa.Domain.Identity;
using Elvorysa.Persistence.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Elvorysa.Persistence.Finance;
public sealed class GstInvoiceService(ElvorysaDbContext db,IOptions<GstInvoiceOptions> options,IGstInvoicePdfRenderer pdf,TimeProvider clock):IGstInvoices
{
    private static GatewayConfigurationException Error(string message,int status=409)=>new(message,status);
    private static T Read<T>(string? raw) where T:class
    {
        try{return raw is null?throw Error("Required historical snapshot missing."):JsonSerializer.Deserialize<T>(raw)??throw Error("Required historical snapshot missing.");}
        catch(JsonException){throw Error("Invalid historical snapshot; manual review required.");}
    }
    private static GstInvoiceDocument Document(Invoice row)
    {
        var data=Read<GstInvoiceData>(row.TaxBreakdownJson);
        if(data.Version!=1||data.Lines is null||data.Lines.Length==0||data.Total!=row.Total)
            throw Error("Legacy or invalid invoice snapshot; manual review required.");
        return new(row.Id,row.InvoiceNumber,row.InvoiceDate,Read<GstInvoiceSeller>(row.SellerSnapshot),Read<GstInvoiceBuyer>(row.BuyerSnapshot),data);
    }
    public async Task<GstInvoiceDocument> Get(Guid orderId,Guid? customer,CancellationToken ct)
    {
        if(!await db.Orders.AsNoTracking().AnyAsync(x=>x.Id==orderId&&(!customer.HasValue||x.UserId==customer),ct))throw Error("Order not found.",404);
        var rows=await db.Invoices.AsNoTracking().Where(x=>x.OrderId==orderId).Take(2).ToListAsync(ct);
        if(rows.Count==0)throw Error("No issued invoice found.",404);
        if(rows.Count!=1)throw Error("Multiple historical invoices; manual review required.");
        return Document(rows[0]);
    }
    public async Task<GstInvoicePdf> Pdf(Guid orderId,Guid? customer,CancellationToken ct)
    {
        var doc=await Get(orderId,customer,ct);
        return new(doc.Number.Replace('/','-')+".pdf",pdf.Render(doc));
    }
    public async Task<GstInvoiceDocument> Issue(Guid orderId,Guid actor,CancellationToken ct)
    {
        if(!options.Value.Enabled)throw Error("GST invoice issuance is disabled.",503);
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        await StockWriteLock.AcquireAsync(db,ct);
        var order=await db.Orders.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==orderId,ct)??throw Error("Order not found.",404);
        if(await db.Invoices.AnyAsync(x=>x.OrderId==orderId,ct))
        {var existing=await Get(orderId,null,ct);await tx.CommitAsync(ct);return existing;}
        if(order.OrderStatus is not ("Confirmed" or "Processing" or "Packed")||order.PaymentStatus!="Paid"||order.UserId is null||order.Currency!="INR")
            throw Error("Only paid domestic orders before dispatch can be issued.");
        if(order.Shipping!=0||order.Loyalty!=0)throw Error("Delivery tax or loyalty tender requires manual review.");
        var mixed=Elvorysa.Persistence.Rewards.RewardLifecycle.Mixed(order);
        if(mixed&&!options.Value.MixedTenderEnabled)throw Error("Mixed tender invoice issuance is disabled.");
        var payment=await db.Payments.AsNoTracking().SingleOrDefaultAsync(x=>x.OrderId==orderId&&x.Gateway=="Razorpay"&&x.Status=="Paid"&&x.Amount==order.GrandTotal&&x.Currency=="INR"&&x.PaidAt!=null,ct)??throw Error("Verified captured payment is required.");
        if(string.IsNullOrWhiteSpace(payment.TransactionId)||!await db.PaymentTransactions.AnyAsync(x=>x.PaymentId==payment.Id&&x.Type=="RazorpayCaptured"&&x.Amount==payment.Amount&&x.GatewayReference==payment.TransactionId,ct))
            throw Error("Verified capture record is missing.");
        var intent=await db.PaymentTransactions.AsNoTracking().SingleOrDefaultAsync(x=>x.PaymentId==payment.Id&&x.Type=="RazorpayCreateIntent",ct)??throw Error("Payment mode missing.");
        try
        {
            using var json=JsonDocument.Parse(intent.ResponseJson??"{}");
            if(!json.RootElement.TryGetProperty("Mode",out var mode)||mode.ValueKind!=JsonValueKind.Number||mode.GetInt32()!=(int)PaymentGatewayMode.Live)
                throw Error("Test orders cannot receive statutory invoice numbers.");
        }
        catch(JsonException){throw Error("Invalid payment mode.");}
        if(mixed)await Elvorysa.Persistence.Rewards.RewardLifecycle.Verify(db,order,PaymentGatewayMode.Live.ToString(),ct);
        if(await db.Refunds.AnyAsync(x=>x.PaymentId==payment.Id,ct))throw Error("Existing refunds require accounting review.");
        var seller=Read<GstInvoiceSeller>(order.GstSellerSnapshot);
        if(string.IsNullOrWhiteSpace(seller.Gstin)||!StoreSettingsRules.GstinShape(seller.Gstin,seller.StateCode)||!GstInvoiceRules.SupportedSeller(seller.StateCode)||
           string.IsNullOrWhiteSpace(seller.LegalName)||string.IsNullOrWhiteSpace(seller.Address)||string.IsNullOrWhiteSpace(seller.City)||string.IsNullOrWhiteSpace(seller.PostalCode))
            throw Error("Historical seller registration details are incomplete.");
        var address=await db.OrderAddresses.AsNoTracking().SingleOrDefaultAsync(x=>x.OrderId==orderId&&x.Type=="Shipping"&&x.Country=="IN",ct)??throw Error("Historical Indian delivery address required.");
        var state=GstInvoiceRules.StateCode(address.State)??throw Error("Unknown delivery state; accounting review required.");
        var buyer=new GstInvoiceBuyer(address.FullName,address.AddressLine1+" "+address.AddressLine2,address.City,address.State,state,address.PostalCode);
        var rows=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==orderId).OrderBy(x=>x.Id).ToListAsync(ct);
        if(rows.Count==0||rows.Count>50)throw Error("Unsupported invoice line count.");
        var lines=new List<GstInvoiceLine>();
        foreach(var line in rows)
        {
            if(!GstInvoiceRules.Hsn(line.HsnSnapshot)||line.Quantity<=0||line.UnitPrice<0||line.Discount<0||line.TaxRate<=0||line.TaxRate>100)
                throw Error("Missing historical eight-digit HSN or unsupported tax rate for SKU "+line.Sku+".");
            var taxable=line.UnitPrice*line.Quantity-line.Discount;
            if(taxable<=0||CheckoutDiscountRules.Round(taxable*line.TaxRate/100m)!=line.TaxAmount||taxable+line.TaxAmount!=line.Total)
                throw Error("Line tax snapshot does not reconcile.");
            var split=GstInvoiceRules.Split(line.TaxAmount,seller.StateCode,state);
            lines.Add(new(line.Id,line.Sku,line.ProductName,line.HsnSnapshot!,line.Quantity,line.UnitPrice,line.Discount,taxable,line.TaxRate,split.Cgst,split.Sgst,split.Igst,line.Total));
        }
        var data=new GstInvoiceData(1,order.OrderNumber,lines.ToArray(),rows.Sum(x=>x.UnitPrice*x.Quantity),rows.Sum(x=>x.Discount),lines.Sum(x=>x.Taxable),lines.Sum(x=>x.Cgst),lines.Sum(x=>x.Sgst),lines.Sum(x=>x.Igst),lines.Sum(x=>x.Total),order.GrandTotal,order.Wallet,order.GiftCardAmount);
        if(data.Subtotal!=order.Subtotal||data.Discount!=order.Discount||data.Cgst+data.Sgst+data.Igst!=order.Tax||data.Total!=order.GrandTotal+order.Wallet+order.GiftCardAmount)
            throw Error("Invoice totals do not reconcile to order.");
        var now=clock.GetUtcNow();var day=FinanceDates.IndiaDate(now);
        var prefix=seller.Prefix+"/"+GstInvoiceRules.FinancialYear(day)+"/";
        // All issuers use the same transaction lock. Historical/external series must be reconciled before enabling.
        var numbers=await db.Invoices.AsNoTracking().Where(x=>x.InvoiceNumber.StartsWith(prefix)).Select(x=>x.InvoiceNumber).ToListAsync(ct);
        var last=0;
        foreach(var number in numbers)
        {
            var suffix=number[prefix.Length..];
            if(suffix.Length!=5||!suffix.All(char.IsAsciiDigit)||!int.TryParse(suffix,out var serial)||serial<1)throw Error("Existing invoice sequence requires review.");
            last=Math.Max(last,serial);
        }
        var row=new Invoice{OrderId=orderId,InvoiceNumber=GstInvoiceRules.Number(seller.Prefix,day,last+1),InvoiceDate=now,CreatedAt=now,Total=data.Total,SellerSnapshot=JsonSerializer.Serialize(seller),BuyerSnapshot=JsonSerializer.Serialize(buyer),TaxBreakdownJson=JsonSerializer.Serialize(data)};
        var doc=Document(row);
        // Ensure renderer/license/font are available before consuming a number.
        _=pdf.Render(doc);
        db.Invoices.Add(row);
        Elvorysa.Persistence.Settings.EmailOutboxWriter.Order(db,"INVOICE_ISSUED",order,row.Id.ToString("N"),now,("InvoiceNumber",row.InvoiceNumber));
        db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityId=row.Id,EntityName="Invoice",Action="GstInvoiceIssued",CreatedAt=now});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return doc;
    }
    public async Task<GstCreditPreview[]> CreditPreviews(Guid orderId,CancellationToken ct)
    {
        var doc=await Get(orderId,null,ct);
        var rows=await (from r in db.Refunds.AsNoTracking() join p in db.Payments.AsNoTracking() on r.PaymentId equals (Guid?)p.Id
                        where p.OrderId==orderId&&r.Status=="Succeeded"&&r.RefundedAt!=null
                        orderby r.RefundedAt,r.Id select r).ToListAsync(ct);
        var result=new List<GstCreditPreview>();
        foreach(var refund in rows)
        {
            var items=await db.ReturnItems.AsNoTracking().Where(x=>x.ReturnRequestId==refund.ReturnRequestId).ToListAsync(ct);
            var original=items.Select(x=>doc.Data.Lines.SingleOrDefault(l=>l.OrderItemId==x.OrderItemId)).ToArray();
            // Full-line returns can exactly reuse invoice tax components.
            // Partial quantities require a separate component-level paise allocation ledger.
            if(items.Count>0&&items.Select(x=>x.OrderItemId).Distinct().Count()==items.Count&&
                items.Select((x,i)=>original[i] is {} l&&x.Quantity==l.Quantity&&x.RefundAmount==l.Total).All(x=>x)&&
                items.Sum(x=>x.RefundAmount)==refund.Amount)
            {
                result.Add(new(refund.Id,doc.Number,refund.RefundedAt!.Value,refund.Amount,"Full-line tax draft — review required",
                    original.Sum(l=>l!.Taxable),original.Sum(l=>l!.Cgst),original.Sum(l=>l!.Sgst),original.Sum(l=>l!.Igst)));
            }
            else result.Add(new(refund.Id,doc.Number,refund.RefundedAt!.Value,refund.Amount,"Partial or unmatched return — allocation review required"));
        }
        return result.ToArray();
    }
}
