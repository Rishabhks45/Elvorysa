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
    // Test receipts are read-only, never written to the statutory invoice register.
    public async Task<GstInvoicePdf> TestReceipt(Guid orderId,Guid? customer,CancellationToken ct)
    {
        var order=await db.Orders.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==orderId&&(!customer.HasValue||x.UserId==customer),ct)??throw Error("Order not found.",404);
        if(order.PaymentStatus is not ("Paid" or "PartiallyRefunded" or "Refunded"))throw Error("A verified payment is required.",404);
        var payments=await db.Payments.AsNoTracking().Where(x=>x.OrderId==orderId&&x.Gateway=="Razorpay"&&x.PaidAt!=null&&x.Currency=="INR"&&x.Amount==order.GrandTotal&&(x.Status=="Paid"||x.Status=="PartiallyRefunded"||x.Status=="Refunded")).Take(2).ToListAsync(ct);
        if(payments.Count!=1)throw Error("Test payment receipt unavailable.",404);
        var payment=payments[0];
        if(string.IsNullOrWhiteSpace(payment.TransactionId)||!await db.PaymentTransactions.AnyAsync(x=>x.PaymentId==payment.Id&&x.Type=="RazorpayCaptured"&&x.Amount==payment.Amount&&x.GatewayReference==payment.TransactionId,ct))throw Error("Verified capture record is missing.",404);
        var intents=await db.PaymentTransactions.AsNoTracking().Where(x=>x.PaymentId==payment.Id&&x.Type=="RazorpayCreateIntent").Select(x=>x.ResponseJson).Take(2).ToListAsync(ct);
        if(intents.Count!=1)throw Error("Test payment mode not confirmed.",404);
        try
        {
            using var json=JsonDocument.Parse(intents[0]??"{}");
            if(json.RootElement.ValueKind!=JsonValueKind.Object||!json.RootElement.TryGetProperty("Mode",out var mode)||mode.ValueKind!=JsonValueKind.Number||!mode.TryGetInt32(out var value)||value!=(int)PaymentGatewayMode.Test)
                throw Error("Test receipt is only available for verified Test payments.",404);
        }
        catch(JsonException){throw Error("Invalid payment mode.",404);}
        var lines=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==orderId).OrderBy(x=>x.Id)
            .Select(x=>new TestReceiptLine(x.ProductName,x.Sku,x.Quantity,x.UnitPrice,x.Discount,x.TaxAmount,x.Total)).ToArrayAsync(ct);
        if(lines.Length==0||lines.Sum(x=>x.Total)+order.Shipping!=order.GrandTotal+order.Wallet+order.GiftCardAmount+order.Loyalty)throw Error("Order totals require reconciliation.");
        var receipt=new TestPaymentReceipt(order.OrderNumber,payment.PaidAt!.Value,payment.TransactionId!,lines,order.Subtotal,order.Discount,order.Tax,order.Shipping,order.Wallet,order.GiftCardAmount,order.Loyalty,payment.Amount);
        return new("TEST-"+order.Id.ToString("N")+".pdf",pdf.RenderTestReceipt(receipt));
    }
    public Task<GstInvoiceDocument> Issue(Guid orderId,Guid actor,CancellationToken ct)=>IssueCore(orderId,actor,ct);

    internal static IQueryable<Guid> LivePaidOrders(ElvorysaDbContext db,DateTimeOffset cutoff)
    {
        var live="{\"Mode\":2}";
        return db.Payments.FromSqlInterpolated($"""
            SELECT p.* FROM payments p
            WHERE p.status='Paid' AND p.currency='INR' AND p.paid_at >= {cutoff}
              AND EXISTS (SELECT 1 FROM payment_transactions t WHERE t.payment_id=p.id
                 AND ((p.gateway='Razorpay' AND t.type='RazorpayCreateIntent') OR
                      (p.gateway='StoreCredits' AND t.type='StoreCreditsCaptured'))
                 AND t.response_json @> CAST({live} AS jsonb))
            """).AsNoTracking().Select(p=>p.OrderId);
    }

    public async Task<IReadOnlyList<Guid>> AutomaticCandidates(DateTimeOffset cutoff,int offset,int limit,CancellationToken ct)
    {
        var paid=LivePaidOrders(db,cutoff);
        return await db.Orders.AsNoTracking().Where(o=>paid.Contains(o.Id)&&o.PaymentStatus=="Paid"&&
            (o.OrderStatus=="Confirmed"||o.OrderStatus=="Processing"||o.OrderStatus=="Packed")&&
            o.CancellationRequestedAt==null&&!db.Invoices.Any(i=>i.OrderId==o.Id))
            .OrderBy(o=>o.PlacedAt).ThenBy(o=>o.Id).Skip(offset).Take(limit).Select(o=>o.Id).ToListAsync(ct);
    }

    public Task<GstInvoiceDocument> IssueAutomatically(Guid orderId,CancellationToken ct)
    {
        if(!options.Value.AutomaticIssuanceEnabled||options.Value.AutomaticIssuanceAfterUtc is null)
            throw Error("Automatic issuance is disabled or activation cutoff missing.",503);
        return IssueCore(orderId,null,ct);
    }

    private async Task<GstInvoiceDocument> IssueCore(Guid orderId,Guid? actor,CancellationToken ct)
    {
        if(!options.Value.Enabled)throw Error("GST invoice issuance is disabled.",503);
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        await StockWriteLock.AcquireAsync(db,ct);
        var order=await db.Orders.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==orderId,ct)??throw Error("Order not found.",404);
        if(await db.Invoices.AnyAsync(x=>x.OrderId==orderId,ct))
        {var existing=await Get(orderId,null,ct);await tx.CommitAsync(ct);return existing;}
        if(order.OrderStatus is not ("Confirmed" or "Processing" or "Packed")||order.PaymentStatus!="Paid"||order.UserId is null||order.Currency!="INR")
            throw Error("Only paid domestic orders before dispatch can be issued.");

        var mixed=Elvorysa.Persistence.Rewards.RewardLifecycle.Mixed(order);
        if(mixed&&!options.Value.MixedTenderEnabled)throw Error("Mixed tender invoice issuance is disabled.");
        var internalPayment=order.GrandTotal==0;
        var provider=internalPayment?"StoreCredits":"Razorpay";
        var settled=internalPayment?order.Wallet+order.GiftCardAmount:order.GrandTotal;
        var payment=await db.Payments.AsNoTracking().SingleOrDefaultAsync(x=>x.OrderId==orderId&&x.Gateway==provider&&x.Status=="Paid"&&x.Amount==settled&&x.Currency=="INR"&&x.PaidAt!=null,ct)??throw Error("Verified settlement is required.");
        if(actor is null&&(order.CancellationRequestedAt.HasValue||payment.PaidAt<options.Value.AutomaticIssuanceAfterUtc))
            throw Error("Automatic issuance requires an eligible order after the configured cutoff.");
        if(string.IsNullOrWhiteSpace(payment.TransactionId)||!await db.PaymentTransactions.AnyAsync(x=>x.PaymentId==payment.Id&&x.Type==(internalPayment?"StoreCreditsCaptured":"RazorpayCaptured")&&x.Amount==payment.Amount&&x.GatewayReference==payment.TransactionId,ct))
            throw Error("Verified capture record is missing.");
        var intent=await db.PaymentTransactions.AsNoTracking().SingleOrDefaultAsync(x=>x.PaymentId==payment.Id&&x.Type==(internalPayment?"StoreCreditsCaptured":"RazorpayCreateIntent"),ct)??throw Error("Payment mode missing.");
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
        var goodsTax=lines.Sum(x=>x.Cgst+x.Sgst+x.Igst);
        if(order.Shipping>0)
        {
            if(!seller.ShippingGstInclusiveApproved||lines.Select(x=>new{x.Hsn,x.Rate}).Distinct().Count()!=1)
                throw Error("Historical approved inclusive shipping treatment and one merchandise HSN/rate required.");
            var principal=lines[0];
            var shippingTax=GstInvoiceRules.InclusiveShippingTax(order.Shipping,principal.Rate);
            var split=GstInvoiceRules.Split(shippingTax,seller.StateCode,state);
            lines.Add(new(Guid.Empty,"DELIVERY","Delivery (incidental to merchandise)",principal.Hsn,1,order.Shipping-shippingTax,0,order.Shipping-shippingTax,principal.Rate,split.Cgst,split.Sgst,split.Igst,order.Shipping));
        }
        var data=new GstInvoiceData(1,order.OrderNumber,lines.ToArray(),rows.Sum(x=>x.UnitPrice*x.Quantity),rows.Sum(x=>x.Discount),lines.Sum(x=>x.Taxable),lines.Sum(x=>x.Cgst),lines.Sum(x=>x.Sgst),lines.Sum(x=>x.Igst),lines.Sum(x=>x.Total),order.GrandTotal,order.Wallet,order.GiftCardAmount,order.Loyalty,order.Shipping);
        if(data.Subtotal!=order.Subtotal||data.Discount!=order.Discount||goodsTax!=order.Tax||data.Total!=order.GrandTotal+order.Wallet+order.GiftCardAmount+order.Loyalty)
            throw Error("Invoice totals do not reconcile to order.");
        var now=clock.GetUtcNow();var day=FinanceDates.IndiaDate(now);
        var prefix=seller.Prefix+"/"+GstInvoiceRules.FinancialYear(day)+"/";
        // All issuers use the same transaction lock. Historical/external series must be reconciled before enabling.
        if(await db.GstCreditNotes.AnyAsync(x=>x.Number.StartsWith(prefix),ct))throw Error("Invoice prefix conflicts with a credit note series.");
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
        db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityId=row.Id,EntityName="Invoice",Action=actor.HasValue?"GstInvoiceIssued":"GstInvoiceAutomaticallyIssued",CreatedAt=now});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return doc;
    }
    private static GstInvoiceDocument CreditDocument(GstCreditNote row)
    {
        var doc=Read<GstInvoiceDocument>(row.DocumentJson);
        if(doc.Id!=row.Id||doc.Number!=row.Number||doc.RefundId!=row.RefundId||doc.Data.Total!=row.Total||doc.OriginalInvoiceNumber is null)
            throw Error("Invalid saved credit note.");
        return doc;
    }
    private async Task<Elvorysa.Domain.Returns.Refund[]> SuccessfulRefunds(Guid orderId,CancellationToken ct)
        =>await (from r in db.Refunds.AsNoTracking() join p in db.Payments.AsNoTracking() on r.PaymentId equals (Guid?)p.Id
                where p.OrderId==orderId&&r.Status=="Succeeded"&&r.RefundedAt!=null
                orderby r.RefundedAt,r.Id select r).ToArrayAsync(ct);
    private async Task<GstInvoiceData> CreditData(GstInvoiceDocument invoice,Elvorysa.Domain.Returns.Refund refund,GstInvoiceDocument[] previous,CancellationToken ct)
    {
        var items=await db.ReturnItems.AsNoTracking().Where(x=>x.ReturnRequestId==refund.ReturnRequestId).ToListAsync(ct);
        if(items.Count==0||items.Any(x=>x.Status!="Inspected"||x.Quantity<=0||x.RefundAmount<=0)||items.Select(x=>x.OrderItemId).Distinct().Count()!=items.Count)
            throw Error("Return items need reconciliation.");
        decimal gateway=refund.Method=="StoreCredits"?0:refund.Amount,wallet=0,gift=0,loyalty=0;
        if(refund.TenderAllocationJson is not null)
        {
            var plan=Read<Elvorysa.Application.Rewards.TenderAllocationSnapshot>(refund.TenderAllocationJson);
            if(plan.Version!=1||plan.Lines is null||plan.Lines.Length!=items.Count||
                plan.Lines.Any(x=>x is null||x.Tender is null||x.Tender.Total!=x.Payable||x.Tender.Amounts().Any(v=>v<0||decimal.Round(v,2)!=v) )||
                plan.Lines.Sum(x=>x.Tender.Gateway)!=gateway||
                items.Any(i=>plan.Lines.Count(l=>l.OrderItemId==i.OrderItemId&&l.Payable==i.RefundAmount)!=1))
                throw Error("Saved refund tender does not reconcile.");
            wallet=plan.Lines.Sum(x=>x.Tender.Wallet);gift=plan.Lines.Sum(x=>x.Tender.GiftCard);loyalty=plan.Lines.Sum(x=>x.Tender.Loyalty);
        }
        if(refund.Method=="StoreCredits"&&(gateway!=0||loyalty!=0||refund.Amount!=wallet+gift)||items.Sum(x=>x.RefundAmount)!=gateway+wallet+gift+loyalty)throw Error("Refund total requires accounting review.");
        var lines=new List<GstInvoiceLine>();
        foreach(var item in items)
        {
            var original=invoice.Data.Lines.SingleOrDefault(x=>x.OrderItemId==item.OrderItemId)??throw Error("Original invoice line missing.");
            var earlier=previous.SelectMany(x=>x.Data.Lines).Where(x=>x.OrderItemId==original.OrderItemId).ToArray();
            lines.Add(GstCreditAllocationRules.Allocate(original,earlier,item.Quantity,item.RefundAmount));
        }
        return new(1,invoice.Data.OrderNumber,lines.ToArray(),lines.Sum(x=>x.UnitPrice*x.Quantity),lines.Sum(x=>x.Discount),lines.Sum(x=>x.Taxable),lines.Sum(x=>x.Cgst),lines.Sum(x=>x.Sgst),lines.Sum(x=>x.Igst),lines.Sum(x=>x.Total),gateway,wallet,gift,loyalty);
    }
    public async Task<GstInvoiceDocument[]> IssuedCredits(Guid orderId,Guid? customer,CancellationToken ct)
    {
        var invoice=await Get(orderId,customer,ct);
        var rows=await db.GstCreditNotes.AsNoTracking().Where(x=>x.InvoiceId==invoice.Id).OrderBy(x=>x.IssuedAt).ThenBy(x=>x.Id).ToListAsync(ct);
        return rows.Select(CreditDocument).ToArray();
    }
    public async Task<GstInvoicePdf> CreditPdf(Guid orderId,Guid refundId,Guid? customer,CancellationToken ct)
    {
        var docs=await IssuedCredits(orderId,customer,ct);
        var doc=docs.SingleOrDefault(x=>x.RefundId==refundId)??throw Error("Credit note not found.",404);
        return new(doc.Number.Replace('/','-')+".pdf",pdf.Render(doc));
    }
    public async Task<GstCreditPreview[]> CreditPreviews(Guid orderId,CancellationToken ct)
    {
        var invoice=await Get(orderId,null,ct);var previous=await IssuedCredits(orderId,null,ct);
        var refunds=await SuccessfulRefunds(orderId,ct);var results=new List<GstCreditPreview>();var blocked=false;
        foreach(var refund in refunds)
        {
            var existing=previous.SingleOrDefault(x=>x.RefundId==refund.Id);
            if(existing is not null)
            {
                results.Add(new(refund.Id,invoice.Number,refund.RefundedAt!.Value,existing.Data.Total,"Issued",existing.Data.Taxable,existing.Data.Cgst,existing.Data.Sgst,existing.Data.Igst,existing.Number));continue;
            }
            if(blocked){results.Add(new(refund.Id,invoice.Number,refund.RefundedAt!.Value,refund.Amount,"Resolve earlier refund first"));continue;}
            try
            {
                var data=await CreditData(invoice,refund,previous,ct);
                results.Add(new(refund.Id,invoice.Number,refund.RefundedAt!.Value,data.Total,"Reconciled — accounting approval required",data.Taxable,data.Cgst,data.Sgst,data.Igst,null,options.Value.Enabled&&options.Value.CreditNotesEnabled));
            }
            catch(GatewayConfigurationException ex){results.Add(new(refund.Id,invoice.Number,refund.RefundedAt!.Value,refund.Amount,ex.Message));}
            blocked=true;
        }
        return results.ToArray();
    }
    public async Task<GstInvoiceDocument> IssueCredit(Guid orderId,Guid refundId,Guid actor,CancellationToken ct)
    {
        if(!options.Value.Enabled||!options.Value.CreditNotesEnabled)throw Error("GST credit note issuance is disabled.",503);
        await using var tx=await db.Database.BeginTransactionAsync(ct);await StockWriteLock.AcquireAsync(db,ct);
        var invoice=await Get(orderId,null,ct);
        var previous=await IssuedCredits(orderId,null,ct);
        var existing=previous.SingleOrDefault(x=>x.RefundId==refundId);
        if(existing is not null){await tx.CommitAsync(ct);return existing;}
        var refunds=await SuccessfulRefunds(orderId,ct);
        var refund=refunds.FirstOrDefault(x=>!previous.Any(p=>p.RefundId==x.Id));
        if(refund is null||refund.Id!=refundId)throw Error("Issue reconciled successful refunds in chronological order.");
        var data=await CreditData(invoice,refund,previous,ct);
        var now=clock.GetUtcNow();var day=FinanceDates.IndiaDate(now);
        var prefix=options.Value.CreditNotePrefix??"";
        _=GstInvoiceRules.Number(prefix,day,1);
        if(prefix==invoice.Seller.Prefix)throw Error("Configure a separate credit note series.");
        var series=prefix+"/"+GstInvoiceRules.FinancialYear(day)+"/";
        if(await db.Invoices.AnyAsync(x=>x.InvoiceNumber.StartsWith(series),ct))throw Error("Credit note prefix conflicts with invoice series.");
        var numbers=await db.GstCreditNotes.AsNoTracking().Where(x=>x.Number.StartsWith(series)).Select(x=>x.Number).ToListAsync(ct);
        int last=0;
        foreach(var n in numbers)
        {
            var suffix=n[series.Length..];
            if(suffix.Length!=5||!suffix.All(char.IsAsciiDigit)||!int.TryParse(suffix,out var serial)||serial<1)throw Error("Credit note sequence requires review.");
            last=Math.Max(last,serial);
        }
        var row=new GstCreditNote{InvoiceId=invoice.Id,RefundId=refund.Id,IssuedBy=actor,Number=GstInvoiceRules.Number(prefix,day,last+1),IssuedAt=now,Total=data.Total};
        var document=new GstInvoiceDocument(row.Id,row.Number,now,invoice.Seller,invoice.Buyer,data,invoice.Number,invoice.IssuedAt,refund.Id);
        row.DocumentJson=JsonSerializer.Serialize(document);
        _=pdf.Render(document);
        db.GstCreditNotes.Add(row);
        db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityId=row.Id,EntityName="GstCreditNote",Action="GstCreditNoteIssued",CreatedAt=now});
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return document;
    }
}
