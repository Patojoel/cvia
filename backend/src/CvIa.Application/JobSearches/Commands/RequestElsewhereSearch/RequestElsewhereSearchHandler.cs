using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.JobSearches.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Application.JobSearches.Commands.RequestElsewhereSearch;

/// <summary>
/// UC-121 R8 : une fois par recherche prise dans notre base. La différence entre le prix du total visé et ce qui est déjà payé est réservée ;
/// budget fermé ou rien à payer de plus : rien n'est pris.
/// </summary>
public sealed class RequestElsewhereSearchHandler(
    IJobSearchRepository searches,
    IAiJobRepository jobs,
    JobSearchAvailability availability,
    ICommandDispatcher commands,
    TimeProvider clock)
    : ICommandHandler<RequestElsewhereSearchCommand, RequestElsewhereSearchResponse>
{
    public async Task<RequestElsewhereSearchResponse> Handle(RequestElsewhereSearchCommand command, CancellationToken cancellationToken)
    {
        // Deux demandes d'un compte passent une à une : la seconde voit la tâche de la première.
        await searches.LockAccount(command.UserId, cancellationToken);
        var search = await searches.FindOfOwner(command.UserId, command.SearchId, cancellationToken) ?? throw new JobSearchNotFound();
        var tasks = await searches.ListTasks(command.UserId, search.Id, cancellationToken);
        var results = await searches.ListResults(command.UserId, search.Id, cancellationToken);
        if (await jobs.FindByKey(command.UserId, command.IdempotencyKey, cancellationToken) is { } sent)
        {
            // Seules les offres de notre base ont leur fiche : le prix réservé se relit d'elles, même après la fin.
            return tasks.Any(task => task.JobId == sent.Id && task.Purpose == JobSearchPurposes.Complete)
                ? new RequestElsewhereSearchResponse(
                    sent.Id, JobSearchRules.ElsewhereFor(results.Count(result => result.Posting.Sheet is not null)).Credits)
                : throw new AiJobKeyReused();
        }

        var now = clock.GetUtcNow();
        var missing = JobSearchRules.ElsewhereFor(results.Count);
        if (tasks.Any(task => task.Purpose != JobSearchPurposes.Rank) || missing.Credits == 0
            || !JobSearchRules.CanComplete(search.RequestedAt, search.Query.To, now))
        {
            throw new JobSearchElsewhereDone();
        }

        JobSearchRules.CheckElsewhereLimits(await searches.Count(command.UserId, now, cancellationToken), missing.Offers);

        // Verrouille le budget jusqu'à la fin de la commande : deux comptes ne prennent pas la dernière place.
        var elsewhere = await availability.Reserve(cancellationToken);
        if (!elsewhere.HasProvider)
        {
            throw new JobSearchUnavailable();
        }

        if (!elsewhere.IsOpen)
        {
            throw new JobSearchElsewhereClosed();
        }

        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId,
                AiJobKinds.OffersSearch,
                missing.Credits,
                command.IdempotencyKey,
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(new JobSearchInput(search.Id), JobSearchInput.Json))),
            cancellationToken);
        await searches.AddTask(
            new JobSearchTask(job.JobId, command.UserId, search.Id, JobSearchPurposes.Complete, now), cancellationToken);
        return new RequestElsewhereSearchResponse(job.JobId, missing.Credits);
    }
}