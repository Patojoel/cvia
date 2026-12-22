using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.Cv.Commands.EditGlobalCv;

/// <summary>UC-036 : gratuit. Une version lue dépassée (autre appareil) : <c>CONCURRENCY_CONFLICT</c> (R11).</summary>
public sealed class EditGlobalCvHandler(IGlobalCvRepository globalCvs, TimeProvider clock) : ICommandHandler<EditGlobalCvCommand, EditGlobalCvResponse>
{
    public async Task<EditGlobalCvResponse> Handle(EditGlobalCvCommand command, CancellationToken cancellationToken)
    {
        var cv = await globalCvs.FindOfOwner(command.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        if (cv.Version != command.Version)
        {
            throw new ConcurrencyConflictError();
        }

        cv.Edit(command.Document, clock.GetUtcNow());
        await globalCvs.Save(cv, cancellationToken);
        return new EditGlobalCvResponse(cv.Version + 1, cv.UpdatedAt);
    }
}