using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.SaveCoverLetter;

/// <summary>
/// Enregistre le texte (une version) et termine la tâche (débit des crédits réservés), dans une transaction. Une écriture dépassée par une
/// réécriture demandée entre-temps (R4) ne remplace pas la lettre : seule la dernière demande compte.
/// </summary>
public sealed class SaveCoverLetterHandler(ICoverLetterRepository letters, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<SaveCoverLetterCommand, SaveCoverLetterResponse>
{
    public async Task<SaveCoverLetterResponse> Handle(SaveCoverLetterCommand command, CancellationToken cancellationToken)
    {
        var letter = await letters.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new CoverLetterNotFound();
        if (letter.JobId == command.JobId)
        {
            letter.Fill(command.Body, clock.GetUtcNow());
            await letters.Save(letter, cancellationToken);
        }

        await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken);
        return new SaveCoverLetterResponse(letter.Id);
    }
}