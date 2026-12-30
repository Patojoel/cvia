using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.JobSearches.Commands.SaveJobSearchResults;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.JobSearches.Jobs;

/// <summary>
/// UC-096 : cherche les annonces, les trie (R5), les compare au CV en un seul appel (R6), puis les enregistre (débit). Rien de nouveau : échec
/// sans nouvelle tentative, crédits rendus (R3). L'assistant en panne n'empêche rien : les offres sont rangées par date, sans niveau.
/// </summary>
public sealed class JobSearchExecutor(
    IJobSearchRepository searches,
    IJobSearchProvider provider,
    ICvAssistant assistant,
    IJobSearchCvReader cvs,
    IQueryDispatcher queries,
    ICommandDispatcher commands,
    TimeProvider clock) : IAiJobExecutor
{
    public string Kind => AiJobKinds.OffersSearch;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<JobSearchInput>(input.Content, JobSearchInput.Json) ?? throw new AiOutputRejected();
        var search = await searches.FindOfOwner(job.UserId, request.SearchId, cancellationToken) ?? throw new JobSearchNotFound();
        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var found = await provider.Find(search.Query, cancellationToken);
        var postings = JobPostings.Keep(found, search.Query, today, await searches.KnownUrls(job.UserId, cancellationToken));
        if (postings.Count == 0)
        {
            throw new NoJobFound();
        }

        var fits = await Compare(search, postings, cancellationToken);
        await commands.Send(new SaveJobSearchResultsCommand(job.UserId, search.Id, JobSearchResults.Order(postings, fits)), cancellationToken);
    }

    private async Task<IReadOnlyList<OfferFit?>> Compare(JobSearch search, IReadOnlyList<JobPosting> postings, CancellationToken cancellationToken)
    {
        // Le CV vient d'être supprimé : la liste garde sa valeur, par date.
        if (await cvs.Find(search.UserId, search.Query.TailoredCvId, cancellationToken) is not { } cv)
        {
            return [];
        }

        try
        {
            var me = await queries.Send(new GetMeQuery(search.UserId), cancellationToken);
            var offers = postings.Select(posting => posting.ToBrief()).ToList();
            return OfferFitRules.Keep(
                cv, offers, await assistant.RankOffers(cv, offers, search.Query.Language, me.CountryCode, cancellationToken));
        }
        catch (DomainError error) when (error is AiUnavailable or AiOutputRejected)
        {
            return [];
        }
    }
}