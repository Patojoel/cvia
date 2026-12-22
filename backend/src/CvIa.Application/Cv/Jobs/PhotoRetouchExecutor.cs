using System.Text.Json;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Commands.SavePhotoRetouch;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Jobs;

/// <summary>Ce que la tâche de retouche garde de la demande : la version de la photo envoyée et l'option de tenue.</summary>
public sealed record PhotoRetouchInput(int PhotoVersion, bool Attire)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
}

/// <summary>UC-046 : retouche l'originale par l'IA, puis enregistre le résultat (débit des 3 crédits). Plus de photo : échec et remboursement.</summary>
public sealed class PhotoRetouchExecutor(ICvPhotoRepository photos, IPhotoRetoucher retoucher, ICommandDispatcher commands) : IAiJobExecutor
{
    public string Kind => AiJobKinds.PhotoRetouch;

    public async Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken)
    {
        var request = JsonSerializer.Deserialize<PhotoRetouchInput>(input.Content, PhotoRetouchInput.Json) ?? throw new AiOutputRejected();
        var photo = await photos.Find(job.UserId, cancellationToken) ?? throw new CvPhotoNotFound();
        if (photo.Version != request.PhotoVersion)
        {
            throw new CvPhotoChanged();
        }

        var retouched = await retoucher.Retouch(photo.Original, request.Attire, cancellationToken);
        await commands.Send(new SavePhotoRetouchCommand(job.UserId, job.Id, request.PhotoVersion, retouched), cancellationToken);
    }
}