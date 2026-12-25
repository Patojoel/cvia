using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.UploadCvPhoto;

/// <summary>
/// UC-040 : type vérifié sur le contenu (R1), photo refaite sans ses données cachées ; une nouvelle photo remplace l'ancienne et efface sa
/// retouche.
/// </summary>
public sealed class UploadCvPhotoHandler(ICvPhotoRepository photos, ICvPhotoImages images, TimeProvider clock)
    : ICommandHandler<UploadCvPhotoCommand, UploadCvPhotoResponse>
{
    public async Task<UploadCvPhotoResponse> Handle(UploadCvPhotoCommand command, CancellationToken cancellationToken)
    {
        var content = await images.ToJpeg(command.Content, cancellationToken);
        var photo = await photos.Find(command.UserId, cancellationToken);
        var isReplaced = photo is not null;
        if (photo is null)
        {
            photo = CvPhoto.Upload(command.UserId, content, clock.GetUtcNow());
        }
        else
        {
            photo.Replace(content, clock.GetUtcNow());
        }

        await photos.Save(photo, cancellationToken);
        return new UploadCvPhotoResponse(photo.Original.ContentType, isReplaced);
    }
}