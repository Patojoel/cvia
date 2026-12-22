using CvIa.Application.Shared;
using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Commands.DeleteCvPhoto;

public sealed class DeleteCvPhotoHandler(ICvPhotoRepository photos) : ICommandHandler<DeleteCvPhotoCommand, DeleteCvPhotoResponse>
{
    public async Task<DeleteCvPhotoResponse> Handle(DeleteCvPhotoCommand command, CancellationToken cancellationToken)
    {
        var photo = await photos.Find(command.UserId, cancellationToken);
        if (photo is null)
        {
            return new DeleteCvPhotoResponse(IsDeleted: false);
        }

        await photos.Delete(photo, cancellationToken);
        return new DeleteCvPhotoResponse(IsDeleted: true);
    }
}