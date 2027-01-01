using CvIa.Application.Billing.Commands.DebitReservedCredits;
using CvIa.Application.Billing.Commands.RefundReservedCredits;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;

namespace CvIa.Application.Ai.Commands.CompleteAiJob;

/// <summary>I.6, étape 3 : la tâche est terminée en succès, ses crédits réservés sont débités et son entrée effacée.</summary>
public sealed class CompleteAiJobHandler(IAiJobRepository jobs, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<CompleteAiJobCommand, CompleteAiJobResponse>
{
    public async Task<CompleteAiJobResponse> Handle(CompleteAiJobCommand command, CancellationToken cancellationToken)
    {
        var job = await jobs.Find(command.UserId, command.JobId, cancellationToken) ?? throw new AiJobNotFound();
        if (!job.Succeed(clock.GetUtcNow()))
        {
            return new CompleteAiJobResponse(job.Id, IsCompleted: false);
        }

        await jobs.Save(job, input: null, cancellationToken);
        if (job.ReservationId is { } reservationId)
        {
            // UC-121 R8 : un prix final de 0 ne se débite pas, toute la réservation revient.
            if (command.Price == 0)
            {
                await commands.Send(new RefundReservedCreditsCommand(job.UserId, reservationId), cancellationToken);
            }
            else
            {
                await commands.Send(new DebitReservedCreditsCommand(job.UserId, reservationId, command.Price), cancellationToken);
            }
        }

        return new CompleteAiJobResponse(job.Id, IsCompleted: true);
    }
}