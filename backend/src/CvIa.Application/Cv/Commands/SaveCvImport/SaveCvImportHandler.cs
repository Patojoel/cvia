using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveCvImport;

/// <summary>Enregistre ce qui a été lu (borné : R7 du PRD) et termine la tâche (débit des 3 crédits), dans une transaction.</summary>
public sealed class SaveCvImportHandler(ICvImportRepository imports, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<SaveCvImportCommand, SaveCvImportResponse>
{
    public async Task<SaveCvImportResponse> Handle(SaveCvImportCommand command, CancellationToken cancellationToken)
    {
        var document = CvDocumentRules.Validate(command.Document);
        await imports.Add(new CvImport(command.JobId, command.UserId, document, clock.GetUtcNow()), cancellationToken);
        await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken);
        return new SaveCvImportResponse(command.JobId);
    }
}