using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Shared;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.SavePhotoRetouch;

/// <summary>
/// Garde la retouche à côté de l'originale et termine la tâche (débit des 3 crédits), dans une transaction. Une image qui n'est pas une
/// photo acceptée est refusée (R7 du PRD) ; une photo remplacée entre-temps aussi (R8). Une tâche déjà en échec a rendu ses crédits :
/// rien n'est enregistré.
/// </summary>
public sealed class SavePhotoRetouchHandler(ICvPhotoRepository photos, ICommandDispatcher commands, TimeProvider clock)
    : ICommandHandler<SavePhotoRetouchCommand, SavePhotoRetouchResponse>
{
    public async Task<SavePhotoRetouchResponse> Handle(SavePhotoRetouchCommand command, CancellationToken cancellationToken)
    {
        if (!(await commands.Send(new CompleteAiJobCommand(command.UserId, command.JobId), cancellationToken)).IsCompleted)
        {
            return new SavePhotoRetouchResponse(command.JobId);
        }

        var photo = await photos.Find(command.UserId, cancellationToken) ?? throw new CvPhotoNotFound();
        try
        {
            photo.ReceiveRetouch(command.PhotoVersion, command.Content, clock.GetUtcNow());
        }
        catch (PhotoNotSupported)
        {
            throw new AiOutputRejected();
        }

        await photos.Save(photo, cancellationToken);
        return new SavePhotoRetouchResponse(command.JobId);
    }
}