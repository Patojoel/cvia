using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveCvImport;

/// <summary>
/// Termine la tâche (débit des 3 crédits) et enregistre ce qui a été lu (borné : R7 du PRD), dans une transaction. Une tâche déjà en échec
/// a rendu ses crédits : rien n'est enregistré.
/// </summary>
public sealed class SaveCvImportHandler(ICvImportRepository imports, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<SaveCvImportCommand, SaveCvImportResponse>
{
    public async Task<SaveCvImportResponse> Handle(SaveCvImportCommand command, CancellationToken cancellationToken)
    {
        var document = CvDocumentRules.Validate(command.Document);
        if (!(await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken)).IsCompleted)
        {
            return new SaveCvImportResponse(command.JobId);
        }

        await imports.Add(new CvImport(command.JobId, command.UserId, document, clock.GetUtcNow()), cancellationToken);
        return new SaveCvImportResponse(command.JobId);
    }
}