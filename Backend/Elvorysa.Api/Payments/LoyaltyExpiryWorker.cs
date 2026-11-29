using Elvorysa.Persistence.Rewards;
namespace Elvorysa.Api.Payments;
public sealed class LoyaltyExpiryWorker(IServiceScopeFactory scopes,IConfiguration config,ILogger<LoyaltyExpiryWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if(!config.GetValue("RewardsEngine:ExpiryWorkerEnabled",true))return;
        while(!ct.IsCancellationRequested)
        {
            try
            {
                await using var scope=scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<LoyaltyLots>().ExpireDue(ct);
            }
            catch(OperationCanceledException) when(ct.IsCancellationRequested){return;}
            catch(Exception ex){logger.LogWarning("Loyalty expiry deferred: {ErrorType}",ex.GetType().Name);}
            await Task.Delay(TimeSpan.FromMinutes(5),ct);
        }
    }
}
