using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.UploadCvPhoto;

/// <summary>UC-040 : type vérifié sur le contenu (R1) ; une nouvelle photo remplace l'ancienne et efface sa retouche.</summary>
public sealed class UploadCvPhotoHandler(ICvPhotoRepository photos, TimeProvider clock) : ICommandHandler<UploadCvPhotoCommand, UploadCvPhotoResponse>
{
    public async Task<UploadCvPhotoResponse> Handle(UploadCvPhotoCommand command, CancellationToken cancellationToken)
    {
        var photo = await photos.Find(command.UserId, cancellationToken);
        var isReplaced = photo is not null;
        if (photo is null)
        {
            photo = CvPhoto.Upload(command.UserId, command.Content, clock.GetUtcNow());
        }
        else
        {
            photo.Replace(command.Content, clock.GetUtcNow());
        }

        await photos.Save(photo, cancellationToken);
        return new UploadCvPhotoResponse(photo.Original.ContentType, isReplaced);
    }
}