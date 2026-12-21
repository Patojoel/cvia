using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Billing.Payments;

/// <summary>Lance <see cref="PaymentReconciler"/> en boucle, toutes les <c>PollIntervalSeconds</c>.</summary>
internal sealed partial class PaymentReconciliationService(
    PaymentReconciler reconciler,
    IOptions<PaymentOptions> options,
    TimeProvider clock,
    ILogger<PaymentReconciliationService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var poll = TimeSpan.FromSeconds(options.Value.PollIntervalSeconds);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await reconciler.RunOnce(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                // Une panne (base coupée) ne doit pas arrêter la relance : on réessaie au tour suivant.
                LogRoundFailed(logger, error.GetType().Name);
            }

            try
            {
                await Task.Delay(poll, clock, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Paiements : tour de relance en échec ({ErrorType})")]
    private static partial void LogRoundFailed(ILogger logger, string errorType);
}