using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CvIa.Infrastructure.JobCatalog.Night;

/// <summary>
/// UC-120 R1 : regarde chaque minute s'il fait nuit. Un passage fini ne recommence pas avant la nuit suivante ; coupé (arrêt de
/// l'API), il reprend où il en était.
/// </summary>
internal sealed partial class NightPass(NightRunner runner, TimeProvider clock, ILogger<NightPass> logger) : BackgroundService
{
    private static readonly TimeSpan Every = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        DateOnly? done = null;
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var night = runner.Tonight(clock.GetUtcNow());
                    if (night is not null && night != done && await runner.Run(anyHour: false, stoppingToken) == NightRunner.Done)
                    {
                        done = night;
                    }
                }
#pragma warning disable CA1031 // Une panne (base absente) n'arrête pas l'API : on réessaie dans une minute.
                catch (Exception error) when (!stoppingToken.IsCancellationRequested)
#pragma warning restore CA1031
                {
                    LogFailed(logger, error.GetType().Name);
                }

                await Task.Delay(Every, clock, stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // L'API s'arrête : ce qui est lu est écrit, le reste sera repris.
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Passage de nuit en échec ({ErrorType})")]
    private static partial void LogFailed(ILogger logger, string errorType);
}