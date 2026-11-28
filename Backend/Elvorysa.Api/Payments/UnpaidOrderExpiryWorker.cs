using Elvorysa.Application.Payments;
using Elvorysa.Persistence;
using Microsoft.EntityFrameworkCore;
namespace Elvorysa.Api.Payments;
public sealed class UnpaidOrderExpiryWorker(IServiceScopeFactory scopes,IConfiguration config,TimeProvider clock,ILogger<UnpaidOrderExpiryWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if(!config.GetValue("OrderExpiry:Enabled",true))return;
        var minutes=Math.Clamp(config.GetValue("OrderExpiry:Minutes",30),15,1440);
        while(!ct.IsCancellationRequested)
        {
            try
            {
                List<Guid> ids;
                await using(var scope=scopes.CreateAsyncScope())
                {
                    var db=scope.ServiceProvider.GetRequiredService<ElvorysaDbContext>();var cutoff=clock.GetUtcNow().AddMinutes(-minutes);
                    ids=await db.Orders.AsNoTracking().Where(x=>x.OrderNumber.StartsWith("EL-")&&x.OrderStatus=="Confirmed"&&x.PaymentStatus=="Pending"&&x.PlacedAt<=cutoff&&!db.Payments.Any(p=>p.OrderId==x.Id)).OrderBy(x=>x.PlacedAt).Take(50).Select(x=>x.Id).ToListAsync(ct);
                }
                foreach(var id in ids)
                {
                    try{await using var scope=scopes.CreateAsyncScope();await scope.ServiceProvider.GetRequiredService<IFulfillmentService>().CancelUnstarted(id,ct);}
                    catch(OperationCanceledException) when(ct.IsCancellationRequested){return;}
                    catch(Exception ex){logger.LogWarning("Order expiry deferred for {OrderId}: {ErrorType}",id,ex.GetType().Name);}
                }
            }
            catch(OperationCanceledException) when(ct.IsCancellationRequested){return;}
            catch(Exception ex){logger.LogWarning("Order expiry scan unavailable: {ErrorType}",ex.GetType().Name);}
            await Task.Delay(TimeSpan.FromMinutes(1),ct);
        }
    }
}
