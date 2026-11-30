using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Google.Apis.Auth.OAuth2;
using Elvorysa.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
namespace Elvorysa.Api.Settings;

public sealed class FirebasePushOptions
{
    public bool Enabled {get;set;}
    public string ProjectId {get;set;}="";
}

public sealed class FirebasePushWorker(IServiceScopeFactory scopes,IHttpClientFactory clients,
    IOptions<FirebasePushOptions> options,ILogger<FirebasePushWorker> logger):BackgroundService
{
    private GoogleCredential? credential;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if(!options.Value.Enabled)return;
        if(!System.Text.RegularExpressions.Regex.IsMatch(options.Value.ProjectId,"^[a-z0-9][a-z0-9-]{4,62}$"))
        {logger.LogWarning("Firebase push project ID is not configured.");return;}
        while(!stoppingToken.IsCancellationRequested)
        {
            try
            {
                credential??=(await GoogleCredential.GetApplicationDefaultAsync(stoppingToken))
                    .CreateScoped("https://www.googleapis.com/auth/firebase.messaging");
                using var scope=scopes.CreateScope();
                var db=scope.ServiceProvider.GetRequiredService<ElvorysaDbContext>();
                await Queue(db,stoppingToken);
                var sent=await Deliver(db,stoppingToken);
                await Task.Delay(sent?TimeSpan.FromSeconds(2):TimeSpan.FromSeconds(20),stoppingToken);
            }
            catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){break;}
            catch(Exception)
            {
                // Never log device tokens, request bodies, OAuth credentials or raw provider errors.
                logger.LogWarning("Push notification processing failed.");
                await Task.Delay(TimeSpan.FromSeconds(60),stoppingToken);
            }
        }
    }
    private static async Task Queue(ElvorysaDbContext db,CancellationToken ct)
    {
        // Reuse already committed commerce events; no payment or email status mutation.
        // Only registrations that existed when the event happened may receive it.
        await db.Database.ExecuteSqlRawAsync("""
            INSERT INTO push_deliveries(id,event_id,device_id,generation,status,attempts,next_attempt_at)
            SELECT gen_random_uuid(),e.id,d.id,d.generation,'Pending',0,now()
            FROM email_outbox e JOIN push_devices d ON d.user_id=e.user_id
            JOIN refresh_tokens s ON s.id=d.session_id AND s.user_id=d.user_id
            JOIN users u ON u.id=d.user_id
            WHERE e.code IN ('ORDER_CONFIRMED','PAYMENT_CONFIRMED','ORDER_SHIPPED','ORDER_DELIVERED','REFUND_CONFIRMED')
              AND e.created_at>=now()-interval '1 day' AND e.created_at>=d.registered_at
              AND d.last_seen_at>=now()-interval '30 days'
              AND s.revoked_at IS NULL AND s.expires_at>now() AND u.is_active AND NOT u.is_deleted AND u.role=3
              AND NOT EXISTS(SELECT 1 FROM push_deliveries p WHERE p.event_id=e.id AND p.device_id=d.id AND p.generation=d.generation)
            ORDER BY e.created_at,e.id,d.id LIMIT 100
            ON CONFLICT(event_id,device_id,generation) DO NOTHING;
            """,ct);
        await db.Database.ExecuteSqlRawAsync("""
            DELETE FROM push_deliveries WHERE next_attempt_at<now()-interval '30 days';
            DELETE FROM push_devices d WHERE last_seen_at<now()-interval '30 days'
                OR NOT EXISTS(SELECT 1 FROM refresh_tokens s WHERE s.id=d.session_id AND s.user_id=d.user_id AND s.revoked_at IS NULL AND s.expires_at>now());
            """,ct);
    }
    private async Task<bool> Deliver(ElvorysaDbContext db,CancellationToken ct)
    {
        var now=DateTimeOffset.UtcNow;
        await db.PushDeliveries.Where(x=>x.Status=="Sending"&&x.LeaseUntil<=now)
            .ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Status,"Unknown").SetProperty(x=>x.LeaseId,(Guid?)null).SetProperty(x=>x.LeaseUntil,(DateTimeOffset?)null),ct);
        Elvorysa.Domain.Settings.PushDelivery? row;
        await using(var tx=await db.Database.BeginTransactionAsync(ct))
        {
            var rows=await db.PushDeliveries.FromSqlInterpolated($"""
                SELECT * FROM push_deliveries WHERE status IN ('Pending','Retry') AND next_attempt_at<={now}
                ORDER BY next_attempt_at,id LIMIT 1 FOR UPDATE SKIP LOCKED
                """).ToListAsync(ct);
            row=rows.SingleOrDefault();
            if(row is not null)
            {
                row.Status="Sending";row.Attempts++;row.LeaseId=Guid.NewGuid();row.LeaseUntil=now.AddMinutes(3);
                await db.SaveChangesAsync(ct);
            }
            await tx.CommitAsync(ct);
        }
        if(row is null)return false;
        var device=await (from d in db.PushDevices.AsNoTracking()
            join e in db.EmailOutbox.AsNoTracking() on d.UserId equals e.UserId
            join s in db.RefreshTokens.AsNoTracking() on d.SessionId equals s.Id
            join u in db.Users.AsNoTracking() on d.UserId equals u.Id
            where d.Id==row.DeviceId&&d.Generation==row.Generation&&e.Id==row.EventId&&
                e.CreatedAt>=now.AddDays(-1)&&e.CreatedAt>=d.RegisteredAt&&s.UserId==d.UserId&&s.RevokedAt==null&&s.ExpiresAt>now&&
                u.IsActive&&!u.IsDeleted&&u.Role==Elvorysa.Domain.Identity.UserRole.Customer
            select d).SingleOrDefaultAsync(ct);
        var status="Skipped";
        if(device is not null)
        {
            try
            {
                var token=await ((ITokenAccess)credential!).GetAccessTokenForRequestAsync(cancellationToken:ct);
                using var request=new HttpRequestMessage(HttpMethod.Post,$"https://fcm.googleapis.com/v1/projects/{options.Value.ProjectId}/messages:send");
                request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
                // Generic signal only: no payment amount, order ID or personal data in lock-screen payload.
                request.Content=JsonContent.Create(new {message=new {token=device.Token,
                    notification=new {title="ELVORYSA",body="You have a store update. Open the app to view details."},
                    android=new {ttl="3600s"},apns=new {headers=new Dictionary<string,string>{{"apns-expiration",now.AddHours(1).ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture)}}}}});
                using var client=clients.CreateClient("ElvorysaFirebase");
                using var response=await client.SendAsync(request,ct);
                if(response.IsSuccessStatusCode)status="Accepted";
                else
                {
                    var invalid=false;
                    if(response.StatusCode==HttpStatusCode.NotFound)
                    {
                        using var error=JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
                        if(error.RootElement.TryGetProperty("error",out var err)&&err.TryGetProperty("details",out var details)&&details.ValueKind==JsonValueKind.Array)
                            invalid=details.EnumerateArray().Any(x=>x.TryGetProperty("errorCode",out var code)&&code.GetString()=="UNREGISTERED");
                    }
                    if(invalid)await db.PushDevices.Where(x=>x.Id==device.Id&&x.Generation==device.Generation).ExecuteDeleteAsync(ct);
                    status= !invalid&&row.Attempts<3&&response.StatusCode==HttpStatusCode.TooManyRequests ? "Retry" : "Failed";
                }
            }
            catch(Exception) when(!ct.IsCancellationRequested){status="Unknown";}
        }
        var lease=row.LeaseId;
        await db.PushDeliveries.Where(x=>x.Id==row.Id&&x.LeaseId==lease&&x.Status=="Sending")
            .ExecuteUpdateAsync(s=>s.SetProperty(x=>x.Status,status).SetProperty(x=>x.NextAttemptAt,now.AddMinutes(15))
                .SetProperty(x=>x.LeaseId,(Guid?)null).SetProperty(x=>x.LeaseUntil,(DateTimeOffset?)null),ct);
        return true;
    }
}
