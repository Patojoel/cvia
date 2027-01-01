using CvIa.Application.JobCatalog.Commands.CloseSourcePage;
using CvIa.Application.JobCatalog.Commands.OpenSourceReading;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;

namespace CvIa.Application.JobCatalog.Night;

/// <summary>
/// UC-120 R11, phase 3 : une annonce sortie de la liste ne part que si sa page est fermée, introuvable ou refusée. Un site qui ne
/// répond pas ne fait rien partir.
/// </summary>
public sealed class NightMissingPages(
    INightWork work, IPostingPage pages, NightRefusals refusals, ISiteCourtesy courtesy, ICommandDispatcher commands)
{
    private const int Batch = 50;

    public async Task Run(
        NightRun run,
        NightSource source,
        Func<CancellationToken, Task<bool>> mayRead,
        Action<Exception> onError,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(onError);
        var batch = await work.MissingPages(source.Id, run.Night, Guid.Empty, Batch, cancellationToken);
        if (batch.Count == 0)
        {
            return;
        }

        var reading = await run.Write(commands, new OpenSourceReadingCommand(source.Id, run.Night));
        courtesy.AtNight(mayRead);
        var refused = 0;
        while (batch.Count > 0)
        {
            foreach (var page in batch)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var failure = page.IsRefused ? NightStops.Blocked : (await pages.Read(page.Url, cancellationToken)).Failure;
                    if (failure == NightStops.SourceStopped)
                    {
                        return;
                    }

                    if (failure == NightStops.Blocked && !page.IsRefused
                        && (++refused == NightRefusals.MaxPerNight || !await refusals.SiteStillAnswers(source.Id, run.Night, cancellationToken)))
                    {
                        return;
                    }

                    // Sortie de la liste et refusée, alors que le site répond : personne ne la lit plus.
                    if (failure is "not_found" or NightStops.Blocked)
                    {
                        await run.Write(commands, new CloseSourcePageCommand(reading.ReadingId, page.Id));
                    }
                }
                catch (Exception error) when (PostingAnalyzer.IsTrap(error, cancellationToken))
                {
                    onError(error);
                }
            }

            batch = await work.MissingPages(source.Id, run.Night, batch[^1].Id, Batch, cancellationToken);
        }
    }
}