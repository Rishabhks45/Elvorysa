using System.Data;
using Elvorysa.Application.Finance;
using Elvorysa.Application.Catalog;
using Elvorysa.Application.Rewards;
using System.Text.Json;
using Elvorysa.Contracts;
using Elvorysa.Domain.Fulfillment;
using Microsoft.EntityFrameworkCore;

namespace Elvorysa.Persistence.Finance;

public sealed class FinanceReader(ElvorysaDbContext db):IFinanceReader
{
    // A Razorpay intent stores its immutable payment mode as a numeric enum in JSON.
    // Exclude payments with missing/unknown intent rather than mixing test and live.
    private IQueryable<Payment> Captures(PaymentGatewayMode mode)
    {
        var intent="{\"Mode\":"+(int)mode+"}";
        return db.Payments.FromSqlInterpolated($"""
            SELECT p.* FROM payments p
            WHERE p.gateway = 'Razorpay'
              AND EXISTS (SELECT 1 FROM payment_transactions t
                          WHERE t.payment_id = p.id AND t.type = 'RazorpayCreateIntent'
                            AND t.response_json @> CAST({intent} AS jsonb))
            """).AsNoTracking().Where(p=>p.Currency=="INR"&&p.PaidAt!=null&&(p.Status=="Paid"||p.Status=="PartiallyRefunded"||p.Status=="Refunded"));
    }
    private IQueryable<Payment> Settled(PaymentGatewayMode mode)
    {
        var intent="{\"Mode\":"+(int)mode+"}";
        return db.Payments.FromSqlInterpolated($"""
            SELECT p.* FROM payments p WHERE p.gateway IN ('Razorpay','StoreCredits')
            AND EXISTS (SELECT 1 FROM payment_transactions t WHERE t.payment_id=p.id
                AND ((p.gateway='Razorpay' AND t.type='RazorpayCreateIntent') OR (p.gateway='StoreCredits' AND t.type='StoreCreditsCaptured' AND t.status='Paid'))
                AND t.response_json @> CAST({intent} AS jsonb))
            """).AsNoTracking().Where(p=>p.Currency=="INR"&&p.PaidAt!=null&&(p.Status=="Paid"||p.Status=="PartiallyRefunded"||p.Status=="Refunded"));
    }
    private IQueryable<Payment> SettledDuring(FinanceSearch s)
    {
        var start=FinanceDates.Start(s.From);var end=FinanceDates.Start(s.To.AddDays(1));
        return Settled(s.Mode).Where(p=>p.PaidAt>=start&&p.PaidAt<end);
    }
    private IQueryable<Payment> Paid(FinanceSearch s)
    {
        var start=FinanceDates.Start(s.From);var to=FinanceDates.Start(s.To.AddDays(1));
        return Captures(s.Mode).Where(p=>p.PaidAt>=start&&p.PaidAt<to);
    }
    private static string Term(FinanceSearch s)=>s.Query?.Trim().ToUpperInvariant()??"";
    private static async Task<PageResult<T>> Page<T>(IQueryable<T> q,FinanceSearch s,CancellationToken ct)
        =>new(await q.Skip((s.Page-1)*s.PageSize).Take(s.PageSize).ToListAsync(ct),await q.CountAsync(ct),s.Page,s.PageSize);
    private static RewardTender RefundTender(Elvorysa.Domain.Returns.Refund refund)
    {
        if(refund.TenderAllocationJson is null)
        {
            if(refund.Method!="Razorpay")throw new CatalogException("Historical refund requires reconciliation.",409);
            return new(refund.Amount,0,0,0);
        }
        TenderAllocationSnapshot? plan;
        try{plan=JsonSerializer.Deserialize<TenderAllocationSnapshot>(refund.TenderAllocationJson);}
        catch(JsonException){throw new CatalogException("Historical refund requires reconciliation.",409);}
        if(plan is null||plan.Version!=1||plan.Lines is not {Length:>0}||plan.Lines.Any(x=>x is null||x.Tender is null||
            x.Tender.Total!=x.Payable||x.Tender.Amounts().Any(v=>v<0||decimal.Round(v,2)!=v)))
            throw new CatalogException("Historical refund requires reconciliation.",409);
        var total=RewardAllocationRules.Sum(plan.Lines.Select(x=>x.Tender));
        if(refund.Method=="Razorpay"?total.Gateway!=refund.Amount:refund.Method!="StoreCredits"||total.Gateway!=0||total.Total!=refund.Amount)
            throw new CatalogException("Historical refund requires reconciliation.",409);
        return total;
    }
    public async Task<FinanceOverview> Overview(FinanceSearch s,CancellationToken ct)
    {
        // Repeatable read keeps all totals and chart points aligned to one snapshot.
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
        var paid=Paid(s);
        var start=FinanceDates.Start(s.From);var to=FinanceDates.Start(s.To.AddDays(1));
        var refunds=from r in db.Refunds.AsNoTracking()
                    join p in Captures(s.Mode) on r.PaymentId equals (Guid?)p.Id
                    where r.Status=="Succeeded"&&r.RefundedAt>=start&&r.RefundedAt<to select r;
        var orders=from o in db.Orders.AsNoTracking() join p in paid on o.Id equals p.OrderId select o;
        var captured=await paid.SumAsync(p=>p.Amount,ct);
        var refunded=await refunds.SumAsync(r=>r.Amount,ct);
        var paidOrders=await paid.Select(p=>p.OrderId).Distinct().CountAsync(ct);
        var customers=await orders.Where(o=>o.UserId!=null).Select(o=>o.UserId).Distinct().CountAsync(ct);
        var periods=new List<FinancePeriod>();
        // Use calendar months clipped to the chosen inclusive India-local date range.
        for(var day=s.From;day<=s.To;)
        {
            var next=new DateOnly(day.Year,day.Month,1).AddMonths(1);
            var end=next>s.To.AddDays(1)?s.To.AddDays(1):next;
            var a=FinanceDates.Start(day);var b=FinanceDates.Start(end);
            var cohort=paid.Where(p=>p.PaidAt>=a&&p.PaidAt<b);
            var gross=await cohort.SumAsync(p=>p.Amount,ct);
            var refund=await refunds.Where(r=>r.RefundedAt>=a&&r.RefundedAt<b).SumAsync(r=>r.Amount,ct);
            periods.Add(new(day.ToString("MMM yyyy",System.Globalization.CultureInfo.InvariantCulture),gross,refund,gross-refund,await cohort.Select(p=>p.OrderId).Distinct().CountAsync(ct)));
            day=end;
        }
        var settled=SettledDuring(s);
        var settledOrders=from o in db.Orders.AsNoTracking() join p in settled on o.Id equals p.OrderId select o;
        var credits=await settledOrders.SumAsync(o=>o.Wallet+o.Loyalty+o.GiftCardAmount,ct);
        var settledCount=await settled.Select(x=>x.OrderId).Distinct().CountAsync(ct);
        var allRefunds=from r in db.Refunds.AsNoTracking() join p in Settled(s.Mode) on r.PaymentId equals (Guid?)p.Id
                       where r.Status=="Succeeded"&&r.RefundedAt>=start&&r.RefundedAt<to select r;
        decimal wallet=0,loyalty=0,gift=0;
        await foreach(var r in allRefunds.AsAsyncEnumerable().WithCancellation(ct))
        {var split=RefundTender(r);wallet+=split.Wallet;loyalty+=split.Loyalty;gift+=split.GiftCard;}
        await tx.CommitAsync(ct);
        return new(new(captured,refunded,captured-refunded,paidOrders,customers,paidOrders==0?0:decimal.Round(captured/paidOrders,2),captured+credits,credits,wallet+loyalty+gift,settledCount,wallet,loyalty,gift),periods.ToArray(),s.Mode);
    }
    public async Task<PageResult<FinanceSale>> Sales(FinanceSearch s,CancellationToken ct)
    {
        var term=Term(s);
        var q=from o in db.Orders.AsNoTracking()
              join p in SettledDuring(s) on o.Id equals p.OrderId
              where term==""||o.OrderNumber.ToUpper().Contains(term)
              orderby p.PaidAt descending,p.Id
              select new FinanceSale(o.Id,o.OrderNumber,p.PaidAt!.Value,o.Subtotal,o.Tax,o.Shipping,o.Discount,p.Gateway=="Razorpay"?p.Amount:0m,
                 db.Refunds.Where(r=>r.PaymentId==p.Id&&r.Status=="Succeeded"&&r.Method=="Razorpay").Sum(r=>(decimal?)r.Amount)??0m,p.Status,o.Wallet+o.Loyalty+o.GiftCardAmount,
                 db.Refunds.Where(r=>r.PaymentId==p.Id&&r.Status=="Succeeded"&&r.Method=="StoreCredits").Sum(r=>(decimal?)r.Amount)??0m,p.Gateway??"Unknown");
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead,ct);
        var page=await Page(q,s,ct);
        var ids=page.Items.Select(x=>x.OrderId).ToArray();
        var refunds=await (from r in db.Refunds.AsNoTracking() join p in Settled(s.Mode) on r.PaymentId equals (Guid?)p.Id
                           where ids.Contains(p.OrderId)&&r.Status=="Succeeded" select new{p.OrderId,Refund=r}).ToListAsync(ct);
        var splits=refunds.GroupBy(x=>x.OrderId).ToDictionary(g=>g.Key,g=>RewardAllocationRules.Sum(g.Select(x=>RefundTender(x.Refund))));
        var result=page.Items.Select(x=>{var a=splits.GetValueOrDefault(x.OrderId)??new RewardTender(0,0,0,0);
            return x with{LifetimeRefunded=a.Gateway,InternalRefunded=a.Wallet+a.Loyalty+a.GiftCard,WalletRefunded=a.Wallet,LoyaltyRefunded=a.Loyalty,GiftCardRefunded=a.GiftCard};}).ToArray();
        await tx.CommitAsync(ct);return new(result,page.TotalCount,page.Page,page.PageSize);
    }
    public Task<PageResult<FinanceProduct>> Products(FinanceSearch s,CancellationToken ct)
    {
        var term=Term(s);var paidOrders=SettledDuring(s).Select(x=>x.OrderId).Distinct();
        var q=from i in db.OrderItems.AsNoTracking()
              where paidOrders.Contains(i.OrderId)&&(term==""||i.Sku.ToUpper().Contains(term)||i.ProductName.ToUpper().Contains(term)||i.BrandName.ToUpper().Contains(term))
              group i by new {i.Sku,i.ProductName,i.BrandName} into g
              orderby g.Sum(x=>x.Total) descending,g.Key.Sku,g.Key.ProductName,g.Key.BrandName
              select new FinanceProduct(g.Key.Sku,g.Key.ProductName,g.Key.BrandName,g.Sum(x=>x.Quantity),g.Sum(x=>x.Total),g.Sum(x=>x.TaxAmount));
        return Page(q,s,ct);
    }
    public Task<PageResult<FinanceCustomer>> Customers(FinanceSearch s,CancellationToken ct)
    {
        var term=Term(s);
        var q=from p in SettledDuring(s) join o in db.Orders.AsNoTracking() on p.OrderId equals o.Id
              join u in db.Users.AsNoTracking() on o.UserId equals (Guid?)u.Id into users
              from u in users.DefaultIfEmpty()
              let name=u==null?"Guest / unavailable":u.FirstName+" "+u.LastName
              where term==""||name.ToUpper().Contains(term)
              group new {p,o} by new {o.UserId,Name=name} into g
              orderby g.Sum(x=>x.o.GrandTotal+x.o.Wallet+x.o.Loyalty+x.o.GiftCardAmount) descending,g.Key.UserId
              select new FinanceCustomer(g.Key.UserId,g.Key.Name,g.Select(x=>x.o.Id).Distinct().Count(),g.Sum(x=>x.p.Gateway=="Razorpay"?x.p.Amount:0m),g.Max(x=>x.p.PaidAt)!.Value,g.Sum(x=>x.o.Wallet+x.o.Loyalty+x.o.GiftCardAmount),g.Sum(x=>x.o.GrandTotal+x.o.Wallet+x.o.Loyalty+x.o.GiftCardAmount));
        return Page(q,s,ct);
    }
    public Task<PageResult<FinanceInvoice>> Invoices(FinanceSearch s,CancellationToken ct)
    {
        var a=FinanceDates.Start(s.From);var b=FinanceDates.Start(s.To.AddDays(1));var term=Term(s);
        var ids=Settled(s.Mode).Select(p=>p.OrderId);
        var q=from i in db.Invoices.AsNoTracking() join o in db.Orders.AsNoTracking() on i.OrderId equals o.Id
              where ids.Contains(o.Id)&&i.InvoiceDate>=a&&i.InvoiceDate<b&&(term==""||i.InvoiceNumber.ToUpper().Contains(term)||o.OrderNumber.ToUpper().Contains(term))
              orderby i.InvoiceDate descending,i.Id
              select new FinanceInvoice(i.Id,i.OrderId,o.OrderNumber,i.InvoiceNumber,i.InvoiceDate,i.Total);
        return Page(q,s,ct);
    }
    public async Task<FinanceInvoicePreview> Preview(Guid orderId,PaymentGatewayMode mode,CancellationToken ct)
    {
        if(!Enum.IsDefined(mode))throw new CatalogException("Invalid payment mode.");
        var o=await db.Orders.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==orderId,ct)??throw new CatalogException("Order not found.",404);
        var p=await Settled(mode).Where(x=>x.OrderId==orderId).OrderBy(x=>x.PaidAt).FirstOrDefaultAsync(ct)??throw new CatalogException("Captured order not found in this mode.",404);
        var items=await db.OrderItems.AsNoTracking().Where(x=>x.OrderId==orderId).OrderBy(x=>x.Id)
            .Select(x=>new FinanceInvoiceLine(x.Sku,x.ProductName,x.Quantity,x.UnitPrice,x.Discount,x.TaxRate,x.TaxAmount,x.Total)).ToArrayAsync(ct);
        return new(o.Id,o.OrderNumber,p.PaidAt!.Value,o.Subtotal,o.Tax,o.Shipping,o.Discount,o.GrandTotal+o.Wallet+o.Loyalty+o.GiftCardAmount,items);
    }
}
