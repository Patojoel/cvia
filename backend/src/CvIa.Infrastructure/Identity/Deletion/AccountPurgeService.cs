using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Identity.Deletion;

/// <summary>Lance <see cref="AccountPurger"/> en boucle, toutes les <c>IntervalMinutes</c> (UC-011).</summary>
internal sealed partial class AccountPurgeService(
    AccountPurger purger,
    IOptions<AccountPurgeOptions> options,
    TimeProvider clock,
    ILogger<AccountPurgeService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(options.Value.IntervalMinutes);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await purger.RunOnce(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                // Une panne (base coupée) n'arrête pas la tâche : on réessaie au tour suivant.
                LogRoundFailed(logger, error.GetType().Name);
            }

            try
            {
                await Task.Delay(interval, clock, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Purge des comptes : tour en échec ({ErrorType})")]
    private static partial void LogRoundFailed(ILogger logger, string errorType);
}