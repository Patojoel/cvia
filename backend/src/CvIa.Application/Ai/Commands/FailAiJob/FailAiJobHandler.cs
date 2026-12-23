using CvIa.Application.Billing.Commands.RefundReservedCredits;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;

namespace CvIa.Application.Ai.Commands.FailAiJob;

/// <summary>I.6, étape 4 : la tâche est terminée en échec, ses crédits sont rendus (PRD R8) et son entrée effacée.</summary>
public sealed class FailAiJobHandler(IAiJobRepository jobs, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<FailAiJobCommand, FailAiJobResponse>
{
    public async Task<FailAiJobResponse> Handle(FailAiJobCommand command, CancellationToken cancellationToken)
    {
        var job = await jobs.Find(command.UserId, command.JobId, cancellationToken) ?? throw new AiJobNotFound();
        if (!job.Fail(command.ErrorCode, clock.GetUtcNow()))
        {
            return new FailAiJobResponse(job.Id, IsFailed: false);
        }

        await jobs.Save(job, input: null, cancellationToken);
        if (job.ReservationId is { } reservationId)
        {
            await commands.Send(new RefundReservedCreditsCommand(job.UserId, reservationId), cancellationToken);
        }

        return new FailAiJobResponse(job.Id, IsFailed: true);
    }
}