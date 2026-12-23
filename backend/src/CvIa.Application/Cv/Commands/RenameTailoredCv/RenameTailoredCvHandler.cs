using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.Cv.Commands.RenameTailoredCv;

public sealed class RenameTailoredCvHandler(ITailoredCvRepository tailoredCvs) : ICommandHandler<RenameTailoredCvCommand, RenameTailoredCvResponse>
{
    public async Task<RenameTailoredCvResponse> Handle(RenameTailoredCvCommand command, CancellationToken cancellationToken)
    {
        var cv = await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        if (cv.Version != command.Version)
        {
            throw new ConcurrencyConflictError();
        }

        cv.Rename(command.Title);
        await tailoredCvs.Save(cv, cancellationToken);
        return new RenameTailoredCvResponse(cv.Id, cv.Version + 1, cv.Title);
    }
}