using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.JobSearches.Jobs;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Application.JobSearches.Commands.RequestJobSearch;

/// <summary>
/// UC-096, UC-112 : vérifie la demande, rouvre la même recherche de moins de 24 heures, même restée sans résultat (R10), puis refuse sans rien
/// prendre sans CV (R2), au-delà des limites du compte ou si le service est fermé (R13). Ensuite seulement, le prix demandé est réservé (R1).
/// </summary>
public sealed class RequestJobSearchHandler(
    IJobSearchRepository searches,
    IAiJobRepository jobs,
    IJobSearchCvReader cvs,
    JobSearchAvailability availability,
    ICommandDispatcher commands,
    TimeProvider clock)
    : ICommandHandler<RequestJobSearchCommand, RequestJobSearchResponse>
{
    public async Task<RequestJobSearchResponse> Handle(RequestJobSearchCommand command, CancellationToken cancellationToken)
    {
        await searches.LockAccount(command.UserId, cancellationToken);
        if (await searches.FindOfOwner(command.UserId, command.SearchId, cancellationToken) is { } replayed)
        {
            return new RequestJobSearchResponse(replayed.Id, IsReused: false, JobSearchRules.PriceOf(replayed.Query.Offers));
        }

        var now = clock.GetUtcNow();
        var query = JobSearchRules.CheckScope(JobSearchRules.Check(command.Query), DateOnly.FromDateTime(now.UtcDateTime));
        if (await searches.FindLatest(command.UserId, query.Hash(), now - JobSearchRules.Day, cancellationToken) is { } latest
            && (await searches.ListTasks(command.UserId, latest.Id, cancellationToken))
                .LastOrDefault(task => task.Purpose == JobSearchPurposes.Elsewhere) is { } elsewhereTask
            && await jobs.Find(command.UserId, elsewhereTask.JobId, cancellationToken) is { } done
            && (done.Status != AiJobStatus.Failed || done.Completion?.ErrorCode == NoJobFound.ErrorCode))
        {
            return new RequestJobSearchResponse(latest.Id, IsReused: true, Credits: 0);
        }

        if (await cvs.Find(command.UserId, query.TailoredCvId, cancellationToken) is null)
        {
            throw JobSearchCvs.Missing(query.TailoredCvId);
        }

        JobSearchRules.CheckLimits(await searches.Count(command.UserId, now, cancellationToken), query.Offers);

        // Verrouille le budget jusqu'à la fin de la commande : deux demandes ne prennent pas la dernière place.
        var elsewhere = await availability.Reserve(cancellationToken);
        if (!elsewhere.HasProvider)
        {
            throw new JobSearchUnavailable();
        }

        if (!elsewhere.IsOpen)
        {
            throw new JobSearchElsewhereClosed();
        }

        var credits = JobSearchRules.PriceOf(query.Offers);
        var input = new JobSearchInput(command.SearchId);
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.OffersSearch,
                credits,
                command.IdempotencyKey,
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(input, JobSearchInput.Json))),
            cancellationToken);
        await searches.Add(JobSearch.Request(command.SearchId, command.UserId, query, now), cancellationToken);
        await searches.AddTask(
            new JobSearchTask(job.JobId, command.UserId, command.SearchId, JobSearchPurposes.Elsewhere, now), cancellationToken);
        return new RequestJobSearchResponse(command.SearchId, IsReused: false, credits);
    }
}