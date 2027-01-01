using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.JobSearches.Commands.SaveJobSearchRanking;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Application.JobSearches.Jobs;

/// <summary>
/// UC-121 R6 : compare les offres déjà données au CV, en un seul appel. L'assistant en panne : la tâche échoue et se redemande ; les offres
/// restent, rangées par date.
/// </summary>
public sealed class JobSearchRankingExecutor(
    IJobSearchRepository searches,
    ICvAssistant assistant,
    IJobSearchCvReader cvs,
    IQueryDispatcher queries,
    ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.OffersRank;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<JobSearchInput>(input.Content, JobSearchInput.Json) ?? throw new AiOutputRejected();
        var search = await searches.FindOfOwner(job.UserId, request.SearchId, cancellationToken) ?? throw new JobSearchNotFound();
        var cv = await cvs.Find(job.UserId, search.Query.TailoredCvId, cancellationToken)
            ?? throw JobSearchCvs.Missing(search.Query.TailoredCvId);
        var results = await searches.ListResults(job.UserId, search.Id, cancellationToken);
        var me = await queries.Send(new GetMeQuery(job.UserId), cancellationToken);
        var offers = results.Select(result => result.Posting.ToBrief()).ToList();
        var fits = OfferFitRules.Keep(
            cv, offers, await assistant.RankOffers(cv, offers, search.Query.Language, me.CountryCode, cancellationToken));
        var ranked = results
            .Zip(fits, (result, fit) => (result.Id, fit))
            .Where(pair => pair.fit is not null)
            .Select(pair => (pair.Id, pair.fit!))
            .ToList();
        await commands.Send(new SaveJobSearchRankingCommand(job.UserId, job.Id, search.Id, ranked), cancellationToken);
    }
}