using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveCvImprovement;

/// <summary>
/// Termine la tâche (débit des crédits réservés) et enregistre les propositions, dans une transaction. Une tâche déjà en échec a rendu ses
/// crédits : rien n'est enregistré.
/// </summary>
public sealed class SaveCvImprovementHandler(ICvImprovementRepository improvements, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<SaveCvImprovementCommand, SaveCvImprovementResponse>
{
    public async Task<SaveCvImprovementResponse> Handle(SaveCvImprovementCommand command, CancellationToken cancellationToken)
    {
        var proposals = command.Proposals.Select(CvDocumentRules.Validate).ToList();
        if (!(await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken)).IsCompleted)
        {
            return new SaveCvImprovementResponse(command.JobId);
        }

        await improvements.Add(new CvImprovement(command.JobId, command.UserId, command.Sections, proposals, clock.GetUtcNow()), cancellationToken);
        return new SaveCvImprovementResponse(command.JobId);
    }
}