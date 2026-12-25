using CvIa.Application.Billing.Commands.ReserveCredits;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;

namespace CvIa.Application.Ai.Commands.RequestAiJob;

/// <summary>
/// backend/CLAUDE.md I.6, étape 1 : réserve les crédits (UC-025, commande imbriquée : même transaction) puis enregistre la tâche.
/// Une tâche à 0 crédit ne réserve rien. Solde trop bas : <c>INSUFFICIENT_CREDITS</c>, rien n'est écrit. Même clé : même tâche, sans nouvelle réservation.
/// </summary>
public sealed class RequestAiJobHandler(IAiJobRepository jobs, ICommandDispatcher commands, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<RequestAiJobCommand, RequestAiJobResponse>
{
    /// <summary>Une tâche refusée est remboursée : sans borne, un CV fait pour échouer coûterait des appels IA sans fin.</summary>
    private const int MaxRejectionsPerDay = 10;

    public async Task<RequestAiJobResponse> Handle(RequestAiJobCommand command, CancellationToken cancellationToken)
    {
        var existing = await jobs.FindByKey(command.UserId, command.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return existing.Kind == command.Kind ? new RequestAiJobResponse(existing.Id) : throw new AiJobKeyReused();
        }

        if (command.Credits > 0
            && await jobs.CountFailedSince(command.UserId, AiOutputRejected.ErrorCode, clock.GetUtcNow() - TimeSpan.FromDays(1), cancellationToken) >= MaxRejectionsPerDay)
        {
            throw new AiJobTooManyRejections();
        }

        var jobId = ids.NewId();
        Guid? reservationId = command.Credits == 0
            ? null
            : (await commands.Send(new ReserveCreditsCommand(command.UserId, jobId, command.Credits), cancellationToken)).ReservationId;
        var job = AiJob.Request(jobId, command.UserId, command.Kind, reservationId, command.IdempotencyKey, clock.GetUtcNow());
        await jobs.Save(job, command.Input, cancellationToken);
        return new RequestAiJobResponse(job.Id);
    }
}