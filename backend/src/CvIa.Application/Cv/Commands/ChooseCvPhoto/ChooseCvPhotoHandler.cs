using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.ChooseCvPhoto;

public sealed class ChooseCvPhotoHandler(ICvPhotoRepository photos) : ICommandHandler<ChooseCvPhotoCommand, ChooseCvPhotoResponse>
{
    public async Task<ChooseCvPhotoResponse> Handle(ChooseCvPhotoCommand command, CancellationToken cancellationToken)
    {
        var photo = await photos.Find(command.UserId, cancellationToken) ?? throw new CvPhotoNotFound();
        photo.Use(command.Retouched);
        await photos.Save(photo, cancellationToken);
        return new ChooseCvPhotoResponse(photo.UsesRetouched);
    }
}