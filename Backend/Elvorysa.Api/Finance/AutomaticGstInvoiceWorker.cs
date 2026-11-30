using Elvorysa.Application.Finance;
using Elvorysa.Persistence.Finance;
using Microsoft.Extensions.Options;
namespace Elvorysa.Api.Finance;

public sealed class AutomaticGstInvoiceWorker(IServiceScopeFactory scopes,IOptions<GstInvoiceOptions> options,
    ILogger<AutomaticGstInvoiceWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if(!options.Value.Enabled||!options.Value.AutomaticIssuanceEnabled)return;
        if(options.Value.AutomaticIssuanceAfterUtc is not {} cutoff)
        {logger.LogWarning("Automatic GST invoice issuance requires an explicit activation cutoff.");return;}
        var offset=0;
        while(!ct.IsCancellationRequested)
        {
            try
            {
                IReadOnlyList<Guid> ids;
                await using(var scope=scopes.CreateAsyncScope())
                    ids=await scope.ServiceProvider.GetRequiredService<GstInvoiceService>().AutomaticCandidates(cutoff,offset,25,ct);
                offset=ids.Count<25?0:offset+ids.Count;
                foreach(var id in ids)
                {
                    try
                    {
                        await using var scope=scopes.CreateAsyncScope();
                        await scope.ServiceProvider.GetRequiredService<GstInvoiceService>().IssueAutomatically(id,ct);
                    }
                    catch(OperationCanceledException) when(ct.IsCancellationRequested){return;}
                    catch(Exception ex){logger.LogWarning("GST invoice for {OrderId} deferred for review: {ErrorType}.",id,ex.GetType().Name);}
                }
            }
            catch(OperationCanceledException) when(ct.IsCancellationRequested){return;}
            catch(Exception ex){logger.LogWarning("Automatic invoice scan failed: {ErrorType}.",ex.GetType().Name);}
            await Task.Delay(TimeSpan.FromSeconds(30),ct);
        }
    }
}
