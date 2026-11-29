using Elvorysa.Application.Payments;
using MediatR;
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
                IReadOnlyList<Guid> ids;
                await using(var scope=scopes.CreateAsyncScope())
                {
                    var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                    var cutoff = clock.GetUtcNow().AddMinutes(-minutes);
                    ids = await sender.Send(new ExpiredUnpaidOrderIdsQuery(cutoff, 50), ct);
                }
                foreach(var id in ids)
                {
                    try
                    {
                        await using var scope = scopes.CreateAsyncScope();
                        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                        await sender.Send(new ExpireUnpaidOrderCommand(id), ct);
                    }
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
