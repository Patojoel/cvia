using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;
using CvIa.Domain.Shared.Errors;

namespace CvIa.Application.Cv.Commands.EditTailoredCv;

/// <summary>UC-064 : le document est vérifié (bornes), le score recalculé sur la fiche du moment ; ni le CV global ni les autres CV ne changent (R4).</summary>
public sealed class EditTailoredCvHandler(ITailoredCvRepository tailoredCvs, IQueryDispatcher queries)
    : ICommandHandler<EditTailoredCvCommand, EditTailoredCvResponse>
{
    public async Task<EditTailoredCvResponse> Handle(EditTailoredCvCommand command, CancellationToken cancellationToken)
    {
        var cv = await tailoredCvs.FindOfOwner(command.UserId, command.TailoredCvId, cancellationToken) ?? throw new TailoredCvNotFound();
        if (cv.Version != command.Version)
        {
            throw new ConcurrencyConflictError();
        }

        var document = CvDocumentRules.Validate(command.Document);
        var score = await TailoredCvScores.Of(queries, command.UserId, cv.OfferId, document, cancellationToken);
        cv.Edit(document, score);
        await tailoredCvs.Save(cv, cancellationToken);
        return new EditTailoredCvResponse(cv.Id, cv.Version + 1, score);
    }
}