using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.JobApplications;

/// <summary>Lance <see cref="ExpiredContactsPurger"/> toutes les 6 heures.</summary>
internal sealed partial class ExpiredContactsPurgeService(
    ExpiredContactsPurger purger, TimeProvider clock, ILogger<ExpiredContactsPurgeService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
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
                await Task.Delay(Interval, clock, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Contacts périmés : effacement en échec ({ErrorType})")]
    private static partial void LogRoundFailed(ILogger logger, string errorType);
}