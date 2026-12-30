using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.CreateGlobalCv;

/// <summary>Un seul CV global (R6) ; le même envoi répété après une coupure du réseau rend le CV déjà créé. Le brouillon s'efface.</summary>
public sealed class CreateGlobalCvHandler(IGlobalCvRepository globalCvs, ICvDraftRepository drafts, TimeProvider clock)
    : ICommandHandler<CreateGlobalCvCommand, CreateGlobalCvResponse>
{
    public async Task<CreateGlobalCvResponse> Handle(CreateGlobalCvCommand command, CancellationToken cancellationToken)
    {
        var existing = await globalCvs.FindOfOwner(command.UserId, cancellationToken);
        if (existing is not null)
        {
            return existing.Id == command.GlobalCvId ? new CreateGlobalCvResponse(existing.Id, existing.Version) : throw new GlobalCvExists();
        }

        var draft = await drafts.Find(command.UserId, cancellationToken);
        var document = draft is null ? command.Document : command.Document.KeepingLinksOf(draft.Document);
        var cv = GlobalCv.CreateByHand(command.GlobalCvId, command.UserId, document, clock.GetUtcNow());
        await globalCvs.Save(cv, cancellationToken);
        await drafts.Delete(command.UserId, cancellationToken);
        return new CreateGlobalCvResponse(cv.Id, cv.Version);
    }
}