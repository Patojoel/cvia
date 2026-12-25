using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Identity.Queries.GetMe;
using CvIa.Application.JobSearches.Jobs;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Application.JobSearches.Commands.RequestJobSearch;

/// <summary>
/// UC-096 : vérifie la demande (R12), rouvre la même recherche de moins de 24 heures, même restée sans résultat (R10), puis refuse sans rien prendre si le service est
/// fermé (R13), sans CV (R2) ou au-delà des limites du compte. Ensuite seulement, les 2 crédits sont réservés (R1).
/// </summary>
public sealed class RequestJobSearchHandler(
    IJobSearchRepository searches,
    IAiJobRepository jobs,
    IJobSearchCvReader cvs,
    JobSearchAvailability availability,
    IQueryDispatcher queries,
    ICommandDispatcher commands,
    TimeProvider clock)
    : ICommandHandler<RequestJobSearchCommand, RequestJobSearchResponse>
{
    public async Task<RequestJobSearchResponse> Handle(RequestJobSearchCommand command, CancellationToken cancellationToken)
    {
        if (await searches.FindOfOwner(command.UserId, command.SearchId, cancellationToken) is { } replayed)
        {
            return new RequestJobSearchResponse(replayed.Id, IsReused: false, JobSearchRules.Credits);
        }

        var me = await queries.Send(new GetMeQuery(command.UserId), cancellationToken);
        var query = JobSearchRules.Check(new JobSearchQuery(command.Job, command.Town, me.CountryCode, command.Language, command.TailoredCvId));
        var now = clock.GetUtcNow();
        if (await searches.FindLatest(command.UserId, query.Hash(), now - JobSearchRules.Day, cancellationToken) is { } latest
            && await jobs.Find(command.UserId, latest.JobId, cancellationToken) is { } done
            && (done.Status != AiJobStatus.Failed || done.Completion?.ErrorCode == NoJobFound.ErrorCode))
        {
            return new RequestJobSearchResponse(latest.Id, IsReused: true, Credits: 0);
        }

        if (!await availability.IsOpen(cancellationToken))
        {
            throw new JobSearchUnavailable();
        }

        if (await cvs.Find(command.UserId, command.TailoredCvId, cancellationToken) is null)
        {
            throw JobSearchCvs.Missing(command.TailoredCvId);
        }

        JobSearchRules.CheckLimits(await searches.Count(command.UserId, now, cancellationToken));

        var input = new JobSearchInput(command.SearchId);
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.OffersSearch,
                JobSearchRules.Credits,
                command.IdempotencyKey,
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(input, JobSearchInput.Json))),
            cancellationToken);
        await searches.Add(JobSearch.Request(command.SearchId, command.UserId, job.JobId, query, now), cancellationToken);
        return new RequestJobSearchResponse(command.SearchId, IsReused: false, JobSearchRules.Credits);
    }
}