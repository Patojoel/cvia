using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Ai.Jobs;

/// <summary>
/// Lance <see cref="AiJobRunner"/> en boucle ; il attend <c>PollSeconds</c> quand le tour n'a rien terminé. Deux files : une recherche d'offres
/// dure jusqu'à une minute et ne retarde pas une adaptation de CV.
/// </summary>
internal sealed partial class AiJobWorker(AiJobRunner runner, IOptions<AiJobOptions> options, TimeProvider clock, ILogger<AiJobWorker> logger)
    : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => Task.WhenAll(Loop(slow: false, stoppingToken), Loop(slow: true, stoppingToken));

    private async Task Loop(bool slow, CancellationToken stoppingToken)
    {
        var poll = TimeSpan.FromSeconds(options.Value.PollSeconds);
        while (!stoppingToken.IsCancellationRequested)
        {
            var done = 0;
            try
            {
                done = await runner.RunOnce(stoppingToken, slow);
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