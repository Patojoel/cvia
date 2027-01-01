using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using CvIa.Application.JobCatalog.Commands.CompleteSourceReading;
using CvIa.Application.JobCatalog.Commands.DiscardRefusingSource;
using CvIa.Application.JobCatalog.Commands.OpenSourceReading;
using CvIa.Application.JobCatalog.Commands.SaveSourcePage;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog.Night;

/// <summary>
/// UC-120, phase 2 : les pages nouvelles ou modifiées d'une source, écrites une à une, pour qu'une lecture payée ne le soit jamais deux
/// fois. Une page piégée ou en panne n'arrête pas sa source. Le droit de lire est redemandé avant chaque page par la visite du site
/// (<see cref="ISiteCourtesy"/>), qui répond alors <c>source_stopped</c>.
/// </summary>
public sealed class NightSourcePages(
    INightWork work,
    IPostingPage pages,
    IPostingAssistant assistant,
    PostingAnalyzer analyzer,
    NightRefusals refusals,
    ISiteCourtesy courtesy,
    ICommandDispatcher commands,
    TimeProvider clock)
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
        var reading = await run.Write(commands, new OpenSourceReadingCommand(source.Id, run.Night));
        if (reading.IsCompleted || !reading.IsListed)
        {
            return;
        }

        courtesy.AtNight(mayRead);
        var firstSeen = await work.FirstSeenOn(source.Id, cancellationToken);
        string? stop = null;
        PendingPage? last = null;
        var (refused, isAnswering) = (0, false);
        while (stop is null)
        {
            var batch = await work.PendingPages(source.Id, run.Night, last, Batch, cancellationToken);
            if (batch.Count == 0)
            {
                break;
            }

            foreach (var page in batch)
            {
                cancellationToken.ThrowIfCancellationRequested();
                stop = await ReadSafely(run, reading.ReadingId, source, page, page.FirstSeenOn == firstSeen && !page.CarriesPosting, onError, cancellationToken);
                last = page;
                if (stop == NightStops.Blocked)
                {
                    // Une page connue a répondu cette nuit : ce sont ces pages que le site refuse, pas nous. Il n'est pas écarté pour cela.
                    var answers = await refusals.SiteStillAnswers(source.Id, run.Night, cancellationToken);
                    isAnswering |= answers;
                    stop = answers && ++refused < NightRefusals.MaxPerNight ? null
                        : isAnswering ? NightStops.PagesRefused
                        : NightStops.Blocked;
                }

                if (stop is not null)
                {
                    break;
                }
            }
        }

        var outcome = stop is null ? ReadingOutcomes.Done : NightStops.OutcomeOf(stop);
        if (outcome == ReadingOutcomes.Refused)
        {
            // UC-120 R2 : plus rien n'est demandé cette nuit. Refusé une autre nuit encore sans avoir rien pu lire, c'est le site.
            if (await work.IsStillRefusing(source.Id, run.Night, cancellationToken))
            {
                await run.Write(commands, new DiscardRefusingSourceCommand(source.Id, stop!));
            }
            else
            {
                outcome = ReadingOutcomes.Cut;
            }
        }

        await run.Write(commands, new CompleteSourceReadingCommand(reading.ReadingId, source.Id, run.Night, outcome, stop));
    }

    private async Task<string?> ReadSafely(
        NightRun run, Guid readingId, NightSource source, PendingPage page, bool isFirstReading, Action<Exception> onError,
        CancellationToken cancellationToken)
    {
        try
        {
            return await Read(run, readingId, source, page, isFirstReading, cancellationToken);
        }
        // UC-120 : une page piégée n'arrête jamais sa source. La base en panne, elle, arrête la source pour cette nuit.
        catch (Exception error) when (PostingAnalyzer.IsTrap(error, cancellationToken))
        {
            onError(error);
            try
            {
                await Save(run, readingId, page, null, PageOutcomes.Failed, "unreadable");
            }
#pragma warning disable CA1031 // La base en panne : la page attendra la nuit suivante.
            catch (Exception second)
#pragma warning restore CA1031
            {
                onError(second);
            }

            return null;
        }
    }

    /// <returns>Pourquoi la source doit s'arrêter, sinon <c>null</c>.</returns>
    private async Task<string?> Read(
        NightRun run, Guid readingId, NightSource source, PendingPage page, bool isFirstReading, CancellationToken cancellationToken)
    {
        var fetched = await pages.Read(page.Url, cancellationToken);
        if (fetched.Failure is { } failure)
        {
            if (failure == NightStops.SourceStopped)
            {
                return failure;
            }

            // Une page que robots.txt interdit est laissée de côté ; un refus peut venir du site.
            await Save(run, readingId, page, null, PageOutcomes.Failed, failure);
            return failure == NightStops.Blocked ? failure : null;
        }

        // Le bloc de données compte aussi : une date limite avancée n'est souvent écrite que là.
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(
            fetched.VisibleText + fetched.MoneyBeyond + JsonSerializer.Serialize(fetched.Structured))));
        // Le même texte qu'à la dernière lecture : rien à relire ni à repayer.
        if (page.PreviousContentHash == hash && !fetched.AsksMoney)
        {
            await Save(run, readingId, page, hash, outcome: null);
            return null;
        }

        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        // UC-120 R12 : à la première lecture d'une source, une page qui n'écrit aucune date est écartée sans rien dépenser.
        if (isFirstReading && !PostingAnalyzer.AsksMoney(fetched) && !SaysADate(fetched, today))
        {
            await Save(run, readingId, page, hash, PageOutcomes.Undated);
            return null;
        }

        var analysis = await Analyze(run, readingId, source, page, fetched, cancellationToken);
        // UC-120 R6 : une réponse invalide est redemandée une fois.
        if (analysis.Reason == "unreadable_answer")
        {
            analysis = await Analyze(run, readingId, source, page, fetched, cancellationToken);
        }

        switch (analysis.Reason)
        {
            case "ai_unavailable":
                // Plafond atteint ou IA absente : rien n'est écrit, la page attend.
                return null;
            case "unreadable_answer":
                await Save(run, readingId, page, null, PageOutcomes.Failed, analysis.Reason);
                return null;
            case { } setAside:
                await Save(run, readingId, page, hash, setAside);
                return null;
        }

        var reading = analysis.Reading!;
        var kept = reading.Title.Length == 0 ? PageOutcomes.NotAnOffer
            : CatalogPosting.IsAbroad(analysis.Draft!, source.CountryCode) ? PageOutcomes.Abroad
            : isFirstReading && reading.PostedOn is null && reading.Deadline is null ? PageOutcomes.Undated
            : PageOutcomes.Kept;
        var posting = kept == PageOutcomes.Kept
            ? CatalogPosting.From(reading, analysis.Draft!, fetched.VisibleText, source.CountryCode, page.FirstSeenOn)
            : null;
        await Save(run, readingId, page, hash, kept, posting: posting);
        return null;
    }

    private Task<PostingAnalysis> Analyze(
        NightRun run, Guid readingId, NightSource source, PendingPage page, PostingPage fetched, CancellationToken cancellationToken) =>
        analyzer.Analyze(
            page.Url, fetched, source.CountryCode, readingId,
            (text, token) => run.Budget.Read(source.Id, cancel => assistant.Read(text, cancel), token), cancellationToken);

    private static bool SaysADate(PostingPage page, DateOnly today) =>
        page.Structured is { PostedOn: not null } or { Deadline: not null } || PostingDates.Appears(page.VisibleText, today);

    private Task<SaveSourcePageResponse> Save(
        NightRun run, Guid readingId, PendingPage page, string? contentHash, string? outcome, string? reason = null,
        CatalogPosting? posting = null) =>
        run.Write(commands, new SaveSourcePageCommand(
            readingId, page.Id, run.Night, page.ListHash, contentHash, outcome, reason, posting));
}