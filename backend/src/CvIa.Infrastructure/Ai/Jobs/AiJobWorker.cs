using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Ai.Jobs;

/// <summary>
/// Lance <see cref="AiJobRunner"/> en boucle ; il attend <c>PollSeconds</c> quand le tour n'a rien terminé. Trois files : une recherche d'offres
/// dure jusqu'à une minute, un essai de source des minutes ; ni l'une ni l'autre ne retarde une adaptation de CV, ni l'essai une recherche.
/// </summary>
internal sealed partial class AiJobWorker(AiJobRunner runner, IOptions<AiJobOptions> options, TimeProvider clock, ILogger<AiJobWorker> logger)
    : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(Enum.GetValues<AiJobQueue>().Select(queue => Loop(queue, stoppingToken)));

    private async Task Loop(AiJobQueue queue, CancellationToken stoppingToken)
    {
        var poll = TimeSpan.FromSeconds(options.Value.PollSeconds);
        while (!stoppingToken.IsCancellationRequested)
        {
            var done = 0;
            try
            {
                done = await runner.RunOnce(stoppingToken, queue);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error)
            {
                LogRoundFailed(logger, error.GetType().Name);
            }

            if (done > 0)
            {
                continue;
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

    [LoggerMessage(Level = LogLevel.Error, Message = "Tâches IA : tour en échec ({ErrorType})")]
    private static partial void LogRoundFailed(ILogger logger, string errorType);
}