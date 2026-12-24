using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.SaveTailoringProgress;

/// <summary>Le CV adapté du compte, ou <see cref="TailoredCvNotFound"/>.</summary>
public sealed class SaveTailoringProgressHandler(ITailoredCvRepository tailoredCvs)
    : ICommandHandler<SaveTailoringProgressCommand, SaveTailoringProgressResponse>
{
    public async Task<SaveTailoringProgressResponse> Handle(SaveTailoringProgressCommand command, CancellationToken cancellationToken)
    {
        var cv = await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        await tailoredCvs.SaveStep(cv, command.Step, cancellationToken);
        return new SaveTailoringProgressResponse(cv.Id, command.Step);
    }
}