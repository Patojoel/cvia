using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.SaveCvPhoto;

/// <summary>UC-040 : une nouvelle photo remplace l'ancienne et efface sa retouche.</summary>
public sealed class SaveCvPhotoHandler(ICvPhotoRepository photos, TimeProvider clock) : ICommandHandler<SaveCvPhotoCommand, SaveCvPhotoResponse>
{
    public async Task<SaveCvPhotoResponse> Handle(SaveCvPhotoCommand command, CancellationToken cancellationToken)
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
        return new SaveCvPhotoResponse(photo.Original.ContentType, isReplaced);
    }
}