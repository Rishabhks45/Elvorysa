using System.Net;
using System.Net.Mail;
using System.Text.Json;
using Elvorysa.Application.Finance;
using Elvorysa.Application.Settings;
using Elvorysa.Application.Catalog;
using Elvorysa.Contracts;
using Elvorysa.Domain.Settings;
using Elvorysa.Domain.Identity;
using Elvorysa.Persistence.Inventory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Role=Elvorysa.Domain.Identity.UserRole;

namespace Elvorysa.Persistence.Settings;

public sealed class EmailNotificationService(ElvorysaDbContext db,IOptions<EmailNotificationOptions> options,TimeProvider clock,IGstInvoices invoices):IEmailNotificationAdmin
{
    private EmailNotificationOptions Config=>options.Value;
    private DateTimeOffset Now=>clock.GetUtcNow();
    private static readonly string[] RetryableResults=["RetryLimit","PreparationRetryLimit","SmtpPermanentReject","InvalidActiveTemplate","InvalidRenderedTemplate"];
    public async Task<EmailDeliveryOverview> Logs(int page,CancellationToken ct)
    {
        if(page is <1 or >10000)throw new CatalogException("Invalid page.");
        var q=db.EmailOutbox.AsNoTracking();
        var count=await q.CountAsync(ct);
        var now=Now;var oldest=now.AddDays(-7);var cutoff=Config.DeliverEventsAfterUtc??DateTimeOffset.MaxValue;
        var configured=Config.Enabled&&Config.Configured;
        var rows=await q.OrderByDescending(x=>x.CreatedAt).ThenBy(x=>x.Id).Skip((page-1)*24).Take(24)
            .Select(x=>new EmailDeliveryDto(x.Id,x.Code,x.Status,x.Attempts,x.CreatedAt,x.NextAttemptAt,x.CompletedAt,x.LastResult,
                configured&&x.Status=="Failed"&&x.LastResult!=null&&RetryableResults.Contains(x.LastResult)&&x.CreatedAt>=oldest&&x.CreatedAt>=cutoff&&
                !db.UserActivityLogs.Any(l=>l.EntityName=="EmailOutbox"&&l.EntityId==x.Id&&l.Action=="EmailDeliveryManuallyRequeued"))).ToListAsync(ct);
        return new(Config.Enabled,Config.Configured,Config.RecoveryEnabled,new(rows,count,page,24));
    }
    public async Task<bool> Retry(Guid id,Guid actor,CancellationToken ct)
    {
        if(!Config.Enabled||!Config.Configured)throw new CatalogException("Email delivery is disabled or not configured.",503);
        var now=Now;var oldest=now.AddDays(-7);var cutoff=Config.DeliverEventsAfterUtc!.Value;
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var row=await db.EmailOutbox.FromSqlInterpolated($"SELECT * FROM email_outbox WHERE id={id} FOR UPDATE").SingleOrDefaultAsync(ct)
            ??throw new CatalogException("Email event not found.",404);
        if(row.Status!="Failed"||row.LastResult is null||!RetryableResults.Contains(row.LastResult)||row.CreatedAt<oldest||row.CreatedAt<cutoff)
            throw new CatalogException("Only definitively failed, recent deliveries may be retried. Investigate uncertain outcomes separately.",409);
        if(await db.UserActivityLogs.AnyAsync(l=>l.EntityName=="EmailOutbox"&&l.EntityId==row.Id&&l.Action=="EmailDeliveryManuallyRequeued",ct))
            throw new CatalogException("This event has already received a manual retry.",409);
        db.UserActivityLogs.Add(new UserActivityLog{UserId=actor,EntityName="EmailOutbox",EntityId=row.Id,Action="EmailDeliveryManuallyRequeued",CreatedAt=now,OldValues=JsonSerializer.Serialize(new{row.Attempts,row.LastResult})});
        row.Status="Retry";row.Attempts=0;row.NextAttemptAt=now;row.CompletedAt=null;row.LastResult="ManualRetryRequested";
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return true;
    }
    public async Task<CartReminderPreference> Preference(Guid userId,CancellationToken ct)
    {
        var user=await db.Users.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==userId&&x.Role==Role.Customer&&x.IsActive,ct)
            ??throw new CatalogException("Customer not found.",404);
        return new(user.CartReminderOptInAt.HasValue);
    }
    public async Task<CartReminderPreference> SavePreference(Guid userId,bool enabled,CancellationToken ct)
    {
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var user=await db.Users.FromSqlInterpolated($"SELECT * FROM users WHERE id = {userId} FOR UPDATE").IgnoreQueryFilters().SingleOrDefaultAsync(ct);
        if(user is null||user.IsDeleted||!user.IsActive||user.Role!=Role.Customer)throw new CatalogException("Customer not found.",404);
        if(enabled&&!user.EmailVerified)throw new CatalogException("Verify your email before enabling reminders.",409);
        if(enabled&&!user.CartReminderOptInAt.HasValue)user.CartReminderOptInAt=Now;
        if(!enabled)user.CartReminderOptInAt=null;
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);return new(enabled);
    }
    public async Task EnqueueRecovery(CancellationToken ct)
    {
        if(!Config.Enabled||!Config.Configured||!Config.RecoveryEnabled)return;
        var now=Now;var cutoff=now.AddHours(-24);var oldest=now.AddDays(-7);
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        await StockWriteLock.AcquireAsync(db,ct);
        var rows=await (from c in db.Carts.AsNoTracking()
                        join u in db.Users.AsNoTracking() on c.UserId equals (Guid?)u.Id
                        where c.Status=="Active"&&u.IsActive&&u.EmailVerified&&u.Role==Role.Customer&&
                            u.CartReminderOptInAt!=null&&u.CartReminderOptInAt<=cutoff&&
                            (c.UpdatedAt??c.CreatedAt)<=cutoff&&(c.UpdatedAt??c.CreatedAt)>=oldest&&
                            db.CartItems.Any(i=>i.CartId==c.Id)&&
                            !db.Orders.Any(o=>o.UserId==u.Id&&o.CreatedAt>=(c.UpdatedAt??c.CreatedAt))&&
                            !db.EmailOutbox.Any(e=>e.CartId==c.Id&&e.Code=="CART_REMINDER")&&
                            !db.EmailOutbox.Any(e=>e.UserId==u.Id&&e.Code=="CART_REMINDER"&&e.CreatedAt>=oldest)
                        orderby c.UpdatedAt??c.CreatedAt,c.Id
                        select new {c.Id,UserId=u.Id}).Take(20).ToListAsync(ct);
        foreach(var row in rows.GroupBy(x=>x.UserId).Select(g=>g.First()))
            EmailOutboxWriter.Add(db,"CART_REMINDER",row.Id.ToString("N"),row.UserId,now,cartId:row.Id);
        await db.SaveChangesAsync(ct);await tx.CommitAsync(ct);
    }
    private async Task<EmailOutbox?> Claim(CancellationToken ct)
    {
        var now=Now;
        // A process crash or timed-out SMTP response cannot prove non-delivery.
        // Never re-send an expired sending lease automatically.
        await db.EmailOutbox.Where(x=>x.Status=="Sending"&&x.LeaseUntil<=now)
            .ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Status,"Unknown").SetProperty(x=>x.LastResult,"LeaseExpired")
                .SetProperty(x=>x.CompletedAt,(DateTimeOffset?)now).SetProperty(x=>x.LeaseUntil,(DateTimeOffset?)null)
                .SetProperty(x=>x.LeaseId,(Guid?)null),ct);
        await using var tx=await db.Database.BeginTransactionAsync(ct);
        var rows=await db.EmailOutbox.FromSqlInterpolated($"""
            SELECT * FROM email_outbox WHERE status IN ('Pending','Retry') AND next_attempt_at <= {now}
            ORDER BY next_attempt_at, id LIMIT 1 FOR UPDATE SKIP LOCKED
            """).ToListAsync(ct);
        var row=rows.SingleOrDefault();
        if(row is not null){row.Status="Sending";row.LeaseId=Guid.NewGuid();row.LeaseUntil=now.AddMinutes(5);await db.SaveChangesAsync(ct);}
        await tx.CommitAsync(ct);return row;
    }
    private async Task Finish(EmailOutbox row,string status,string result,bool countAttempt,CancellationToken ct,DateTimeOffset? next=null)
    {
        var lease=row.LeaseId;var now=Now;var done=status is not ("Pending" or "Retry");
        await db.EmailOutbox.Where(x=>x.Id==row.Id&&x.Status=="Sending"&&x.LeaseId==lease)
            .ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Status,status).SetProperty(x=>x.LastResult,result)
                .SetProperty(x=>x.Attempts,x=>x.Attempts+(countAttempt?1:0))
                .SetProperty(x=>x.NextAttemptAt,next??now).SetProperty(x=>x.CompletedAt,done?(DateTimeOffset?)now:null)
                .SetProperty(x=>x.LeaseId,(Guid?)null).SetProperty(x=>x.LeaseUntil,(DateTimeOffset?)null),ct);
        db.ChangeTracker.Clear();
    }
    private Task<bool> IsLiveOrder(Guid orderId,CancellationToken ct)
    {
        var mode="{\"Mode\":"+(int)PaymentGatewayMode.Live+"}";
        return db.Payments.FromSqlInterpolated($"""
            SELECT p.* FROM payments p WHERE p.gateway IN ('Razorpay','StoreCredits')
            AND EXISTS (SELECT 1 FROM payment_transactions t WHERE t.payment_id=p.id AND ((p.gateway='Razorpay' AND t.type='RazorpayCreateIntent') OR (p.gateway='StoreCredits' AND t.type='StoreCreditsCaptured' AND t.status='Paid'))
                AND t.response_json @> CAST({mode} AS jsonb))
            """).AsNoTracking().AnyAsync(p=>p.OrderId==orderId&&p.PaidAt!=null&&(p.Status=="Paid"||p.Status=="PartiallyRefunded"||p.Status=="Refunded"),ct);
    }
    public async Task<bool> DeliverOne(CancellationToken ct)
    {
        if(!Config.Enabled||!Config.Configured)return false;
        var row=await Claim(ct);
        if(row is null)return false;
        var now=Now;
        var smtpStarted=false;
        try
        {
            if(row.CreatedAt<Config.DeliverEventsAfterUtc!.Value||row.CreatedAt<now.AddDays(-7))
            {await Finish(row,"Skipped","OutsideDeliveryWindow",false,ct);return true;}
            var user=await db.Users.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==row.UserId&&x.IsActive&&x.Role==Role.Customer,ct);
            if(user is null){await Finish(row,"Skipped","InactiveCustomer",false,ct);return true;}
            if(!user.EmailVerified)
            {await Finish(row,"Pending","AwaitingVerifiedEmail",false,ct,now.AddHours(6));return true;}
            if(!MailAddress.TryCreate(user.Email,out var recipient)||!string.Equals(recipient.Address,user.Email,StringComparison.OrdinalIgnoreCase))
            {await Finish(row,"Failed","InvalidRecipient",false,ct);return true;}
            if(row.OrderId.HasValue)
            {
                if(!await db.Orders.AnyAsync(x=>x.Id==row.OrderId&&x.UserId==row.UserId,ct)||
                    (row.Code!="ORDER_CONFIRMED"&&!await IsLiveOrder(row.OrderId.Value,ct)))
                {await Finish(row,"Skipped","NotLiveOrOwnedOrder",false,ct);return true;}
            }
            if(row.Code=="CART_REMINDER")
            {
                var cutoff=now.AddHours(-24);
                var eligible=Config.RecoveryEnabled&&user.CartReminderOptInAt.HasValue&&user.CartReminderOptInAt<=row.CreatedAt&&row.CartId.HasValue&&
                    await db.Carts.AnyAsync(c=>c.Id==row.CartId&&c.UserId==row.UserId&&c.Status=="Active"&&(c.UpdatedAt??c.CreatedAt)<=cutoff&&
                        (c.UpdatedAt??c.CreatedAt)>=now.AddDays(-7)&&db.CartItems.Any(i=>i.CartId==c.Id)&&
                        !db.Orders.Any(o=>o.UserId==row.UserId&&o.CreatedAt>=(c.UpdatedAt??c.CreatedAt)),ct);
                if(!eligible){await Finish(row,"Skipped","RecoveryNotEligible",false,ct);return true;}
            }
            if(!EmailTemplates.Definitions.TryGetValue(row.Code,out var definition))
            {await Finish(row,"Failed","UnknownEvent",false,ct);return true;}
            var variables=JsonSerializer.Deserialize<Dictionary<string,string>>(row.PayloadJson)??throw new InvalidOperationException("Invalid event payload.");
            variables["FirstName"]=user.FirstName;
            variables["Link"]=Config.StoreOrigin.TrimEnd('/')+(row.Code=="CART_REMINDER"?"/cart":row.OrderId.HasValue?"/account/orders/"+row.OrderId:"/account");
            var template=await db.NotificationTemplates.AsNoTracking().SingleOrDefaultAsync(x=>x.Code==row.Code&&x.Channel=="Email"&&x.IsActive,ct);
            if(template is not null&&!EmailTemplates.Supported(row.Code,template.Subject,template.Body))
            {await Finish(row,"Failed","InvalidActiveTemplate",false,ct);return true;}
            var subject=EmailTemplates.Render(template?.Subject??definition.Subject,variables);
            var body=EmailTemplates.Render(template?.Body??definition.Body,variables);
            if(row.Code=="CART_REMINDER")body+="\n\nManage or disable reminders: "+variables["Link"];
            if(string.IsNullOrWhiteSpace(subject)||subject.Length>500||subject.Any(char.IsControl)||body.Length>24000)
            {await Finish(row,"Failed","InvalidRenderedTemplate",false,ct);return true;}
            using var mail=new MailMessage(new MailAddress(Config.From),recipient){Subject=subject,Body=body,IsBodyHtml=false};
            mail.Headers.Add("Message-ID","<"+row.Id.ToString("N")+"@"+new Uri(Config.StoreOrigin).Host+">");
            if(row.Code=="INVOICE_ISSUED"&&row.OrderId.HasValue)
            {
                var file=await invoices.Pdf(row.OrderId.Value,row.UserId,ct);
                if(file.Content.Length>10*1024*1024){await Finish(row,"Failed","AttachmentTooLarge",false,ct);return true;}
                mail.Attachments.Add(new Attachment(new MemoryStream(file.Content),file.FileName,"application/pdf"));
            }
            // Final consent/account check; no database lock is held across SMTP.
            if(!await db.Users.AnyAsync(u=>u.Id==row.UserId&&u.IsActive&&u.EmailVerified&&u.Email==user.Email&&
                (row.Code!="CART_REMINDER"||u.CartReminderOptInAt==user.CartReminderOptInAt),ct))
            {await Finish(row,"Skipped","RecipientOrConsentChanged",false,ct);return true;}
            using var smtp=new SmtpClient(Config.Host,Config.Port){EnableSsl=true,UseDefaultCredentials=false,Credentials=new NetworkCredential(Config.Username,Config.Password)};
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(ct);timeout.CancelAfter(TimeSpan.FromSeconds(25));
            smtpStarted=true;
            try{await smtp.SendMailAsync(mail,timeout.Token);}
            catch(SmtpException e) when((int)e.StatusCode is >=400 and <500)
            {
                var retry=row.Attempts<4;
                await Finish(row,retry?"Retry":"Failed",retry?"SmtpTemporaryReject":"RetryLimit",true,ct,now.AddMinutes(Math.Pow(2,row.Attempts)*5));
                return true;
            }
            catch(SmtpException e) when((int)e.StatusCode is >=500 and <600)
            {await Finish(row,"Failed","SmtpPermanentReject",true,ct);return true;}
            catch(Exception) when(!ct.IsCancellationRequested)
            {await Finish(row,"Unknown","SmtpOutcomeUncertain",true,ct);return true;}
            await Finish(row,"Accepted","AcceptedBySmtp",true,ct);return true;
        }
        catch(OperationCanceledException) when(ct.IsCancellationRequested){throw;}
        catch(Exception) when(!smtpStarted)
        {
            var retry=row.Attempts<4;
            await Finish(row,retry?"Retry":"Failed",retry?"PreparationFailed":"PreparationRetryLimit",true,ct,now.AddMinutes(Math.Pow(2,row.Attempts)*5));
            return true;
        }
        catch(Exception)
        {
            // If a database write failed after SMTP, retain the lease for Unknown recovery.
            // Never blindly requeue an ambiguous network attempt.
            throw;
        }
    }
}
