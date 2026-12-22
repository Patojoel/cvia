using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.DeleteGlobalCv;

/// <summary>
/// UC-037 : gratuit, les crédits dépensés ne sont pas rendus. Le CV, sa photo (et sa retouche), le brouillon du parcours et les
/// propositions d'amélioration (UC-047) partent
/// ensemble ; la mise en page est oubliée par <c>Documents</c> à la réception de <see cref="GlobalCvDeleted"/>.
/// </summary>
public sealed class DeleteGlobalCvHandler(IGlobalCvRepository globalCvs, ICvPhotoRepository photos, ICvDraftRepository drafts, ICvImprovementRepository improvements, TimeProvider clock)
    : ICommandHandler<DeleteGlobalCvCommand, DeleteGlobalCvResponse>
{
    public async Task<DeleteGlobalCvResponse> Handle(DeleteGlobalCvCommand command, CancellationToken cancellationToken)
    {
        var cv = await globalCvs.FindOfOwner(command.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        var photo = await photos.Find(command.UserId, cancellationToken);
        if (photo is not null)
        {
            await photos.Delete(photo, cancellationToken);
        }

        await drafts.Delete(command.UserId, cancellationToken);
        await improvements.DeleteOfOwner(command.UserId, cancellationToken);
        cv.Delete(clock.GetUtcNow());
        await globalCvs.Delete(cv, cancellationToken);
        return new DeleteGlobalCvResponse(IsDeleted: true);
    }
}