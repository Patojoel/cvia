using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.RestoreCoverLetterVersion;

public sealed class RestoreCoverLetterVersionHandler(ICoverLetterRepository letters, TimeProvider clock)
    : ICommandHandler<RestoreCoverLetterVersionCommand, RestoreCoverLetterVersionResponse>
{
    public async Task<RestoreCoverLetterVersionResponse> Handle(RestoreCoverLetterVersionCommand command, CancellationToken cancellationToken)
    {
        var letter = await letters.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new CoverLetterNotFound();
        var version = await letters.FindVersion(command.UserId, command.TailoredCvId, command.VersionId, cancellationToken)
            ?? throw new TailoredCvVersionNotFound();
        letter.Revert(version.Body, version.Tone, clock.GetUtcNow());
        await letters.Save(letter, cancellationToken);
        return new RestoreCoverLetterVersionResponse(letter.Id);
    }
}