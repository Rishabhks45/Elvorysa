using Elvorysa.Application.Finance;
using Elvorysa.Application.Payments;
using MediatR;
using Microsoft.Extensions.Options;

namespace Elvorysa.Api.Finance;

public sealed class GstInvoiceIssuanceWorker(
    IServiceScopeFactory scopes,
    IOptions<GstInvoiceOptions> options,
    ILogger<GstInvoiceIssuanceWorker> logger) : BackgroundService
{
    private const int BatchSize = 25;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled || options.Value.AutoIssueFromUtc is null)
            return;

        var offset = 0;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15));
        do
        {
            try
            {
                Guid[] ids;
                await using (var scope = scopes.CreateAsyncScope())
                    ids = await scope.ServiceProvider.GetRequiredService<ISender>()
                        .Send(new AutoIssueGstInvoiceCandidatesQuery(offset, BatchSize), stoppingToken);

                // Rotate through candidates so a blocked invoice cannot starve other orders.
                offset = ids.Length < BatchSize ? 0 : offset + BatchSize;
                foreach (var id in ids)
                    await TryIssue(id, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning("Automatic GST invoice scan will retry: {ErrorType}.", ex.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task TryIssue(Guid orderId, CancellationToken ct)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ISender>()
                .Send(new AutoIssueGstInvoiceCommand(orderId), ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (GatewayConfigurationException ex) when (ex.Status is 404 or 409)
        {
            // An order may no longer qualify, or an admin may need to review its snapshots.
            logger.LogDebug("Automatic GST invoice for {OrderId} not issued: {Reason}", orderId, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Automatic GST invoice for {OrderId} will retry: {ErrorType}.", orderId, ex.GetType().Name);
        }
    }
}
