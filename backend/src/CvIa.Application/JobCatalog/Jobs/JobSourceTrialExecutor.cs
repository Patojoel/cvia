using System.Text.Json;

using CvIa.Application.Ai.Commands.FailAiJob;
using CvIa.Application.Ai.Ports;
using CvIa.Application.JobCatalog.Commands.SaveJobSourceTrial;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;

namespace CvIa.Application.JobCatalog.Jobs;

/// <summary>Ce que la tâche d'essai lit.</summary>
public sealed record TrialInput(Guid SourceId, int Revision);

/// <summary>
/// UC-119 R10 : la liste et 5 annonces au plus, hors de toute transaction. Rien n'entre dans la base d'annonces. La source est relue avant
/// chaque page : écartée ou changée, l'essai s'arrête. Trop long, il se termine avec ce qui a été lu.
/// </summary>
public sealed class JobSourceTrialExecutor(
    IJobSourceRepository sources,
    IJobSourceTrialRepository trials,
    IEnumerable<ISourceListReader> readers,
    IPostingPage pages,
    IPostingAssistant assistant,
    PostingAnalyzer analyzer,
    IRobotsFile robots,
    JobCatalogLimits limits,
    ICommandDispatcher commands,
    TimeProvider clock)
    : IAiJobExecutor
{
    public string Kind => AiJobKinds.SourceTrial;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var trial = JsonSerializer.Deserialize<TrialInput>(input.Content)!;
        var source = await sources.Get(trial.SourceId, cancellationToken);
        await ThrowIfNotWanted(trial, cancellationToken);
        if (source.Readiness is not { Missing.Count: 0, RefusesTrial: false })
        {
            throw new JobSourceReadingRefused();
        }

        if (!robots.IsOn)
        {
            throw new JobSiteReadingOff();
        }

        // Relié au jeton de la tâche : l'arrêt de l'API n'est pas un essai trop lent, et la tâche sera reprise.
        using var deadline = new CancellationTokenSource(limits.TrialDuration, clock);
        using var reading = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, deadline.Token);
        var listing = new SourceListing([]);
        var isTooSlow = false;
        List<CatalogReading> postings = [];
        List<RefusedPage> refused = [];
        try
        {
            listing = await ReadList(source.Access, reading.Token);
            foreach (var url in listing.Links.Take(TrialReport.MaxPages))
            {
                await ThrowIfNotWanted(trial, reading.Token);
                var (posting, reason) = await ReadPage(url, source.CountryCode, job.Id, reading.Token);
                if (posting is not null)
                {
                    postings.Add(posting);
                    continue;
                }

                refused.Add(new RefusedPage(url, reason!));
                // Un refus du site arrête tout, sans second essai. Une page que robots.txt interdit n'est pas demandée, les autres se lisent.
                if (reason is "blocked")
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            isTooSlow = true;
        }

        // Aucune page n'a pu être lue faute d'IA : l'essai échoue, sans nouvelle tentative qui relirait et repaierait tout.
        if (postings.Count == 0 && refused.Count > 0 && refused.All(page => page.Reason == "ai_unavailable"))
        {
            await commands.Send(new FailAiJobCommand(job.UserId, job.Id, new AiUnavailable().Code), cancellationToken);
            return;
        }

        var report = new TrialReport(
            listing.Links.Count, isTooSlow && postings.Count == 0 ? "too_slow" : listing.Failure, listing.SuggestedLinkFilter, postings, refused);
        await commands.Send(
            new SaveJobSourceTrialCommand(job.UserId, job.Id, source.Id, trial.Revision, report), cancellationToken);
    }

    private async Task<SourceListing> ReadList(SourceAccess access, CancellationToken cancellationToken)
    {
        var reader = readers.SingleOrDefault(r => r.Mode == access.Mode);
        if (reader is null)
        {
            return new SourceListing([], "platform_unknown");
        }

        try
        {
            return await reader.Read(
                new SourceListRequest(access.ListUrl!, access.Platform, access.LinkFilter, access.RequestBody), cancellationToken);
        }
        catch (Exception error) when (PostingAnalyzer.IsTrap(error, cancellationToken))
        {
            return new SourceListing([], "unreadable");
        }
    }

    private async Task<(CatalogReading? Reading, string? Reason)> ReadPage(
        string url, string countryCode, Guid jobId, CancellationToken cancellationToken)
    {
        try
        {
            var page = await pages.Read(url, cancellationToken);
            if (page.Failure is { } failure)
            {
                return (null, failure);
            }

            var analysis = await analyzer.Analyze(url, page, countryCode, jobId, assistant.Read, cancellationToken);
            return (analysis.Reading, analysis.Reason);
        }
        // Un site peut piéger sa liste ou une page : elle est illisible, le reste se lit.
        catch (Exception error) when (PostingAnalyzer.IsTrap(error, cancellationToken))
        {
            return (null, "unreadable");
        }
    }

    private async Task ThrowIfNotWanted(TrialInput trial, CancellationToken cancellationToken)
    {
        if (!await trials.IsStillWanted(trial.SourceId, trial.Revision, cancellationToken))
        {
            throw new JobSourceReadingRefused();
        }
    }
}