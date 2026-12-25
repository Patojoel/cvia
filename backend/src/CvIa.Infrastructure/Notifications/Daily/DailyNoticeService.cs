using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Notifications.Daily;

/// <summary>Lance <see cref="DailyNoticeRunner"/> en boucle, toutes les <c>IntervalMinutes</c>.</summary>
internal sealed partial class DailyNoticeService(
    DailyNoticeRunner runner, IOptions<DailyNoticeOptions> options, TimeProvider clock, ILogger<DailyNoticeService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(options.Value.IntervalMinutes);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await runner.RunOnce(stoppingToken);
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

    [LoggerMessage(Level = LogLevel.Error, Message = "Tour du jour en échec ({ErrorType})")]
    private static partial void LogRoundFailed(ILogger logger, string errorType);
}