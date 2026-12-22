using System.Text.Json;

using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Cv.Jobs;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.RequestPhotoRetouch;

/// <summary>
/// UC-046 : demande une photo (sinon 404), puis la tâche <c>photo.retouch</c> et ses 3 crédits réservés (R7). L'entrée garde la version
/// de la photo : une photo remplacée entre-temps fait échouer la retouche (R8).
/// </summary>
public sealed class RequestPhotoRetouchHandler(ICvPhotoRepository photos, ICommandDispatcher commands)
    : ICommandHandler<RequestPhotoRetouchCommand, RequestPhotoRetouchResponse>
{
    public const int Credits = 3;

    public async Task<RequestPhotoRetouchResponse> Handle(RequestPhotoRetouchCommand command, CancellationToken cancellationToken)
    {
        var photo = await photos.Find(command.UserId, cancellationToken) ?? throw new CvPhotoNotFound();
        var input = JsonSerializer.SerializeToUtf8Bytes(new PhotoRetouchInput(photo.Version, command.Attire), PhotoRetouchInput.Json);
        var job = await commands.Send(
            new RequestAiJobCommand(command.UserId, AiJobKinds.PhotoRetouch, Credits, command.IdempotencyKey, new AiJobInput("application/json", input)),
            cancellationToken);
        return new RequestPhotoRetouchResponse(job.JobId);
    }
}