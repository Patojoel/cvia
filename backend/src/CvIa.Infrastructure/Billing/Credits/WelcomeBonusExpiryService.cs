using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Billing.Credits;

/// <summary>Lance <see cref="WelcomeBonusExpirer"/> en boucle, toutes les <c>IntervalMinutes</c> (UC-024).</summary>
internal sealed partial class WelcomeBonusExpiryService(
    WelcomeBonusExpirer expirer,
    IOptions<CreditExpiryOptions> options,
    TimeProvider clock,
    ILogger<WelcomeBonusExpiryService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(options.Value.IntervalMinutes);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await expirer.RunOnce(stoppingToken);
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

    [LoggerMessage(Level = LogLevel.Error, Message = "Crédits offerts : tour d'échéance en échec ({ErrorType})")]
    private static partial void LogRoundFailed(ILogger logger, string errorType);
}