using Elvorysa.Application.Settings;
using Elvorysa.Persistence.Settings;
using Microsoft.Extensions.Options;
namespace Elvorysa.Api.Settings;

public sealed class EmailNotificationWorker(IServiceScopeFactory scopes,IOptions<EmailNotificationOptions> options,ILogger<EmailNotificationWorker> logger):BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if(!options.Value.Enabled||!options.Value.Configured)return;
        var nextRecovery=DateTimeOffset.MinValue;
        while(!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if(DateTimeOffset.UtcNow>=nextRecovery)
                {
                    nextRecovery=DateTimeOffset.UtcNow.AddMinutes(15);
                    try
                    {
                        using var recoveryScope=scopes.CreateScope();
                        await recoveryScope.ServiceProvider.GetRequiredService<EmailNotificationService>().EnqueueRecovery(stoppingToken);
                    }
                    catch(Exception) when(!stoppingToken.IsCancellationRequested)
                    {logger.LogWarning("Cart reminder scan failed.");}
                }
                using var scope=scopes.CreateScope();
                var service=scope.ServiceProvider.GetRequiredService<EmailNotificationService>();
                var processed=await service.DeliverOne(stoppingToken);
                await Task.Delay(processed?TimeSpan.FromSeconds(1):TimeSpan.FromSeconds(15),stoppingToken);
            }
            catch(OperationCanceledException) when(stoppingToken.IsCancellationRequested){break;}
            catch(Exception)
            {
                // Never log SMTP credentials, message bodies, recipient addresses or raw exceptions.
                logger.LogWarning("Email queue processing failed; see delivery status after lease recovery.");
                await Task.Delay(TimeSpan.FromSeconds(30),stoppingToken);
            }
        }
    }
}
