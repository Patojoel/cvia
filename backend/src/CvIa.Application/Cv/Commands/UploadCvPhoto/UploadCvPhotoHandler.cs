using CvIa.Application.Cv.Commands.SaveCvPhoto;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Commands.UploadCvPhoto;

/// <summary>UC-040 : type vérifié sur le contenu (R1), photo refaite sans ses données cachées, puis enregistrée.</summary>
public sealed class UploadCvPhotoHandler(ICvPhotoImages images, ICommandDispatcher commands) : ICommandHandler<UploadCvPhotoCommand, UploadCvPhotoResponse>
{
    public async Task<UploadCvPhotoResponse> Handle(UploadCvPhotoCommand command, CancellationToken cancellationToken)
    {
        var content = await images.ToJpeg(command.Content, cancellationToken);
        var saved = await commands.Send(new SaveCvPhotoCommand(command.UserId, content), cancellationToken);
        return new UploadCvPhotoResponse(saved.ContentType, saved.IsReplaced);
    }
}