using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveCvImprovement;

/// <summary>Enregistre les propositions et termine la tâche (débit des crédits réservés), dans une transaction.</summary>
public sealed class SaveCvImprovementHandler(ICvImprovementRepository improvements, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<SaveCvImprovementCommand, SaveCvImprovementResponse>
{
    public async Task<SaveCvImprovementResponse> Handle(SaveCvImprovementCommand command, CancellationToken cancellationToken)
    {
        var proposals = command.Proposals.Select(CvDocumentRules.Validate).ToList();
        await improvements.Add(new CvImprovement(command.JobId, command.UserId, command.Sections, proposals, clock.GetUtcNow()), cancellationToken);
        await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken);
        return new SaveCvImprovementResponse(command.JobId);
    }
}