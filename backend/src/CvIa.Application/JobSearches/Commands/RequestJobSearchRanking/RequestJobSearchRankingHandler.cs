using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.JobSearches.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Application.JobSearches.Commands.RequestJobSearchRanking;

public sealed class RequestJobSearchRankingHandler(
    IJobSearchRepository searches,
    IAiJobRepository jobs,
    ICommandDispatcher commands,
    TimeProvider clock)
    : ICommandHandler<RequestJobSearchRankingCommand, RequestJobSearchRankingResponse>
{
    public async Task<RequestJobSearchRankingResponse> Handle(RequestJobSearchRankingCommand command, CancellationToken cancellationToken)
    {
        await searches.LockAccount(command.UserId, cancellationToken);
        var search = await searches.FindOfOwner(command.UserId, command.SearchId, cancellationToken) ?? throw new JobSearchNotFound();
        var tasks = await searches.ListTasks(command.UserId, search.Id, cancellationToken);
        var rankings = tasks
            .Where(task => task.Purpose == JobSearchPurposes.Rank)
            .ToList();
        if (await jobs.FindByKey(command.UserId, command.IdempotencyKey, cancellationToken) is { } sent)
        {
            return rankings.Exists(task => task.JobId == sent.Id)
                ? new RequestJobSearchRankingResponse(sent.Id)
                : throw new AiJobKeyReused();
        }

        var last = rankings.Count == 0 ? null : await jobs.Find(command.UserId, rankings[^1].JobId, cancellationToken);
        // Le tri demandé à la fin d'une recherche ailleurs (UC-121 R8) n'est pas une relance du candidat.
        var completion = tasks.LastOrDefault(task => task.Purpose == JobSearchPurposes.Complete);
        var isCompleted = completion is not null
            && (await jobs.Find(command.UserId, completion.JobId, cancellationToken))?.Status == AiJobStatus.Succeeded;
        JobSearchRules.CheckRankingRetry(last?.Status == AiJobStatus.Failed, rankings.Count - (isCompleted ? 1 : 0));
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.OffersRank,
                Credits: 0,
                command.IdempotencyKey,
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(new JobSearchInput(search.Id), JobSearchInput.Json))),
            cancellationToken);
        await searches.AddTask(
            new JobSearchTask(job.JobId, command.UserId, search.Id, JobSearchPurposes.Rank, clock.GetUtcNow()), cancellationToken);
        return new RequestJobSearchRankingResponse(job.JobId);
    }
}