using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.RestoreTailoredCvVersion;

public sealed class RestoreTailoredCvVersionHandler(ITailoredCvRepository tailoredCvs, IQueryDispatcher queries)
    : ICommandHandler<RestoreTailoredCvVersionCommand, RestoreTailoredCvVersionResponse>
{
    public async Task<RestoreTailoredCvVersionResponse> Handle(RestoreTailoredCvVersionCommand command, CancellationToken cancellationToken)
    {
        var cv = await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        var document = await tailoredCvs.FindVersion(command.UserId, command.TailoredCvId, command.VersionId, cancellationToken)
            ?? throw new TailoredCvVersionNotFound();
        var score = await TailoredCvScores.Of(queries, command.UserId, cv.OfferId, document, cancellationToken);
        cv.Revert(document, score);
        await tailoredCvs.Save(cv, cancellationToken);
        return new RestoreTailoredCvVersionResponse(cv.Id, score);
    }
}