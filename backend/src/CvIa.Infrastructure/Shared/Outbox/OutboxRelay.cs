using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Shared.Outbox;

/// <summary>Livre en boucle les événements d'intégration en attente, et purge les messages traités une fois par heure.</summary>
internal sealed partial class OutboxRelay(
    OutboxProcessor processor,
    IOptions<OutboxOptions> options,
    TimeProvider clock,
    ILogger<OutboxRelay> logger) : BackgroundService
{
    private static readonly TimeSpan PurgeEvery = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var poll = TimeSpan.FromSeconds(options.Value.PollIntervalSeconds);
        var nextPurge = clock.GetUtcNow();

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                while (await processor.ProcessBatch(stoppingToken) >= options.Value.BatchSize)
                {
                }

                if (clock.GetUtcNow() >= nextPurge)
                {
                    await processor.PurgeProcessed(stoppingToken);
                    nextPurge = clock.GetUtcNow() + PurgeEvery;
                }

                await Task.Delay(poll, clock, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                // Une panne (base coupée) ne doit pas arrêter le relais : on réessaie au tour suivant.
                LogRoundFailed(logger, error.GetType().Name);
                await DelayAfterFailure(poll, stoppingToken);
            }
        }
    }

    private async Task DelayAfterFailure(TimeSpan poll, CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(poll, clock, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // arrêt demandé pendant l'attente
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Outbox : tour du relais en échec ({ErrorType})")]
    private static partial void LogRoundFailed(ILogger logger, string errorType);
}