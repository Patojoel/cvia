using CvIa.Application.Billing.Commands.ReserveCredits;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;

namespace CvIa.Application.Ai.Commands.RequestAiJob;

/// <summary>
/// backend/CLAUDE.md I.6, étape 1 : réserve les crédits (UC-025, commande imbriquée : même transaction) puis enregistre la tâche.
/// Solde trop bas : <c>INSUFFICIENT_CREDITS</c>, rien n'est écrit. Même clé : même tâche, sans nouvelle réservation.
/// </summary>
public sealed class RequestAiJobHandler(IAiJobRepository jobs, ICommandDispatcher commands, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<RequestAiJobCommand, RequestAiJobResponse>
{
    public async Task<RequestAiJobResponse> Handle(RequestAiJobCommand command, CancellationToken cancellationToken)
    {
        var existing = await jobs.FindByKey(command.UserId, command.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return existing.Kind == command.Kind ? new RequestAiJobResponse(existing.Id) : throw new AiJobKeyReused();
        }

        var jobId = ids.NewId();
        var reservation = await commands.Send(new ReserveCreditsCommand(command.UserId, jobId, command.Credits), cancellationToken);
        var job = AiJob.Request(jobId, command.UserId, command.Kind, reservation.ReservationId, command.IdempotencyKey, clock.GetUtcNow());
        await jobs.Save(job, command.Input, cancellationToken);
        return new RequestAiJobResponse(job.Id);
    }
}