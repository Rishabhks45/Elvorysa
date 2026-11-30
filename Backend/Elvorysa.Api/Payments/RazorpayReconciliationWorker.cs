using Elvorysa.Application.Payments;
using MediatR;
using Microsoft.Extensions.Options;

namespace Elvorysa.Api.Payments;

// Durable inbox remains the source of truth. Bounded rotating scan avoids starving newer events.
public sealed class RazorpayReconciliationWorker(IServiceScopeFactory scopes,IOptions<RazorpayCheckoutOptions> options,ILogger<RazorpayReconciliationWorker> logger):BackgroundService
{
    private const int BatchSize = 25;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if(!options.Value.ReconciliationEnabled)return;

        while(!stoppingToken.IsCancellationRequested)
        {
            try
            {
                IReadOnlyList<Guid> ids;
                await using(var scope=scopes.CreateAsyncScope())
                {
                    var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                    ids = await sender.Send(new PendingRazorpayWebhookIdsQuery(options.Value.Mode, 0, BatchSize), stoppingToken);
                }
                foreach(var id in ids)
                {
                    try
                    {
                        await using var scope=scopes.CreateAsyncScope();
                        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                        await sender.Send(new ReconcileRazorpayWebhookCommand(id), stoppingToken);
                    }
                    catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){return;}
                    catch(Exception ex){logger.LogWarning("Razorpay inbox event {EventId} reconciliation attempt failed; {ErrorType}.",id,ex.GetType().Name);}
                }
            }
            catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){return;}
            catch(Exception ex){logger.LogWarning("Razorpay reconciliation scan unavailable: {ErrorType}.",ex.GetType().Name);}
            await Task.Delay(TimeSpan.FromSeconds(30),stoppingToken);
        }
    }
}
