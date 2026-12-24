using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveOfferComparison;

/// <summary>Enregistre les demandes et termine la tâche. Une tâche dépassée (l'offre ou le CV a changé) se termine sans rien écrire.</summary>
public sealed class SaveOfferComparisonHandler(IOfferComparisonRepository comparisons, ICommandDispatcher commands)
    : ICommandHandler<SaveOfferComparisonCommand, SaveOfferComparisonResponse>
{
    public async Task<SaveOfferComparisonResponse> Handle(SaveOfferComparisonCommand command, CancellationToken cancellationToken)
    {
        var comparison = await comparisons.FindOfOwner(command.UserId, command.OfferId, cancellationToken);
        var isCurrent = comparison?.JobId == command.JobId;
        if (isCurrent)
        {
            comparison!.Fill(command.Demands);
            await comparisons.Save(comparison, cancellationToken);
        }

        await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken);
        return new SaveOfferComparisonResponse(command.OfferId, isCurrent);
    }
}