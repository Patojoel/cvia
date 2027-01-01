using CvIa.Application.JobCatalog.Commands.AssessCountry;
using CvIa.Application.JobCatalog.Commands.MarkSourceBroken;
using CvIa.Application.JobCatalog.Commands.MergeTranslation;
using CvIa.Application.JobCatalog.Commands.SweepCatalog;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Night;

/// <summary>
/// UC-120, phase 3 : le ménage. Chaque écriture a sa transaction : coupé, il reprend où il en était. Un morceau en panne n'arrête pas les
/// autres. Il passe même quand l'heure de fin a arrêté la lecture des pages.
/// </summary>
public sealed class NightUpkeep(INightWork work, ICommandDispatcher commands)
{
    private const int Nights = 3;

    public async Task Run(NightRun run, Action<Exception> onError, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(onError);
        await Safely(() => JoinTranslations(run, cancellationToken));
        // Dans cet ordre : une page oubliée peut laisser son annonce sans porteur.
        foreach (var sweep in Enum.GetValues<CatalogSweep>())
        {
            await Safely(() => Sweep(run, sweep, cancellationToken));
        }

        await Safely(async () =>
        {
            foreach (var source in await work.FailingSources(JobSource.MaxFailedNights, run.Night, cancellationToken))
            {
                await run.Write(commands, new MarkSourceBrokenCommand(source.Id, source.FailedNights));
            }
        });
        await Safely(async () =>
        {
            foreach (var country in await work.PreparedCountries(cancellationToken))
            {
                await run.Write(commands, new AssessCountryCommand(country, run.Night));
            }
        });

        async Task Safely(Func<Task> part)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await part();
            }
#pragma warning disable CA1031 // Ce morceau attendra la nuit suivante.
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                onError(error);
            }
        }
    }

    // UC-120 R9 : la plus ancienne reste ; une annonce réunie n'en absorbe plus une autre.
    private async Task JoinTranslations(NightRun run, CancellationToken cancellationToken)
    {
        foreach (var group in await work.Translations(run.Night.AddDays(1 - Nights), cancellationToken))
        {
            List<LikePosting> kept = [];
            foreach (var posting in group)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (kept.Find(first => posting.Face.IsTranslationOf(first.Face)) is { } first)
                {
                    await run.Write(commands, new MergeTranslationCommand(first.Id, posting.Id, run.Night));
                }
                else
                {
                    kept.Add(posting);
                }
            }
        }
    }

    private async Task Sweep(NightRun run, CatalogSweep sweep, CancellationToken cancellationToken)
    {
        int removed;
        do
        {
            cancellationToken.ThrowIfCancellationRequested();
            removed = (await run.Write(commands, new SweepCatalogCommand(sweep, run.Night))).Removed;
        }
        while (removed > 0);
    }
}