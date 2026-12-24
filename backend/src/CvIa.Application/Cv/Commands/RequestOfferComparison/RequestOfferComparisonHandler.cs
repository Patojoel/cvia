using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Cv.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.RequestOfferComparison;

/// <summary>
/// UC-068 : l'offre doit être prête (404, 422) et le CV global présent (404). Même offre et même CV, sans échec : la comparaison qui existe.
/// Sinon une tâche gratuite <c>offer.compare</c> ; les réponses déjà données restent (R10). 40 tâches
/// au plus sur 24 heures.
/// </summary>
public sealed class RequestOfferComparisonHandler(
    IOfferComparisonRepository comparisons, IGlobalCvRepository globalCvs, IAiJobRepository jobs, IQueryDispatcher queries, ICommandDispatcher commands,
    IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<RequestOfferComparisonCommand, RequestOfferComparisonResponse>
{
    public async Task<RequestOfferComparisonResponse> Handle(RequestOfferComparisonCommand command, CancellationToken cancellationToken)
    {
        var language = TailoredCvRules.Language(command.Language);
        var sheet = await TailoredCvScores.SheetOf(queries, command.UserId, command.OfferId, cancellationToken);
        var cv = await globalCvs.FindOfOwner(command.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        var hash = OfferComparisonSource.HashOf(sheet, cv.Document);
        var comparison = await comparisons.FindOfOwner(command.UserId, command.OfferId, cancellationToken);
        if (comparison is not null && comparison.SourceHash == hash)
        {
            var current = await jobs.Find(command.UserId, comparison.JobId, cancellationToken);
            if (comparison.Demands is not null || current?.Status == AiJobStatus.Pending)
            {
                return new RequestOfferComparisonResponse(comparison.Id, comparison.JobId);
            }
        }

        var now = clock.GetUtcNow();
        OfferComparisonRules.CheckDailyLimit(
            await jobs.CountSince(command.UserId, AiJobKinds.OfferCompare, now - OfferComparisonRules.DailyWindow, cancellationToken));
        var input = new OfferCompareInput(command.OfferId, language, hash);
        var job = await commands.Send(
            new RequestAiJobCommand(
                command.UserId, AiJobKinds.OfferCompare, Credits: 0, $"compare:{ids.NewId()}",
                new AiJobInput("application/json", JsonSerializer.SerializeToUtf8Bytes(input, OfferCompareInput.Json))),
            cancellationToken);
        if (comparison is null)
        {
            comparison = OfferComparison.Request(command.OfferId, command.UserId, job.JobId, hash, now);
        }
        else
        {
            comparison.Restart(job.JobId, hash, now);
        }

        await comparisons.Save(comparison, cancellationToken);
        return new RequestOfferComparisonResponse(comparison.Id, job.JobId);
    }
}