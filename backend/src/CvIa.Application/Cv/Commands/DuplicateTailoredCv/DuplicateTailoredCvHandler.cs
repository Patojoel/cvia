using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.DuplicateTailoredCv;

/// <summary>La copie est indépendante : un INSERT strict (id déjà pris : 409).</summary>
public sealed class DuplicateTailoredCvHandler(ITailoredCvRepository tailoredCvs, TimeProvider clock)
    : ICommandHandler<DuplicateTailoredCvCommand, DuplicateTailoredCvResponse>
{
    public async Task<DuplicateTailoredCvResponse> Handle(DuplicateTailoredCvCommand command, CancellationToken cancellationToken)
    {
        var source = await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        var copy = source.Duplicate(command.CopyId, clock.GetUtcNow());
        await tailoredCvs.Save(copy, cancellationToken);
        return new DuplicateTailoredCvResponse(copy.Id);
    }
}