using Elvorysa.Application.Payments;
using Elvorysa.Persistence;
using Elvorysa.Persistence.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Elvorysa.Api.Payments;

// Durable inbox remains the source of truth. Bounded rotating scan avoids starving newer events.
public sealed class RazorpayReconciliationWorker(IServiceScopeFactory scopes,IOptions<RazorpayCheckoutOptions> options,ILogger<RazorpayReconciliationWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if(!options.Value.ReconciliationEnabled)return;
        var offset=0;
        while(!stoppingToken.IsCancellationRequested)
        {
            try
            {
                List<Guid> ids=[];
                await using(var scope=scopes.CreateAsyncScope())
                {
                    var db=scope.ServiceProvider.GetRequiredService<ElvorysaDbContext>();
                    ids=await db.PaymentWebhookEvents.AsNoTracking().Where(x=>x.Provider=="Razorpay"&&x.Mode==options.Value.Mode&&x.Status=="Pending")
                        .OrderBy(x=>x.ReceivedAt).ThenBy(x=>x.Id).Skip(offset).Take(25).Select(x=>x.Id).ToListAsync(stoppingToken);
                }
                offset=ids.Count<25?0:offset+ids.Count;
                foreach(var id in ids)
                {
                    try
                    {
                        await using var scope=scopes.CreateAsyncScope();
                        var db=scope.ServiceProvider.GetRequiredService<ElvorysaDbContext>();
                        var type=await db.PaymentWebhookEvents.Where(x=>x.Id==id&&x.Status=="Pending").Select(x=>x.EventType).SingleOrDefaultAsync(stoppingToken);
                        var service=scope.ServiceProvider.GetRequiredService<RazorpayPayments>();
                        if(type?.StartsWith("refund.",StringComparison.Ordinal)==true)await service.ReconcileEvent(id,stoppingToken);
                        else if(type is not null)await service.ReconcilePaymentEvent(id,stoppingToken);
                    }
                    catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){return;}
                    catch(Exception ex){logger.LogWarning("Razorpay inbox event {EventId} remains pending; {ErrorType}.",id,ex.GetType().Name);}
                }
            }
            catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){return;}
            catch(Exception ex){logger.LogWarning("Razorpay reconciliation scan unavailable: {ErrorType}.",ex.GetType().Name);}
            await Task.Delay(TimeSpan.FromSeconds(30),stoppingToken);
        }
    }
}
