using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.DeleteGlobalCv;

/// <summary>
/// UC-037 : gratuit, les crédits dépensés ne sont pas rendus. Le CV, sa photo (et sa retouche), les imports (UC-034) et les propositions
/// d'amélioration (UC-047) et les comparaisons d'offres (UC-068) partent ensemble ; l'identité reste dans le brouillon pour le prochain CV (UC-038 R12) ; la mise en page est oubliée par <c>Documents</c> à la réception de <see cref="GlobalCvDeleted"/>.
/// </summary>
public sealed class DeleteGlobalCvHandler(IGlobalCvRepository globalCvs, ICvPhotoRepository photos, ICvDraftRepository drafts, ICvImportRepository imports, ICvImprovementRepository improvements,
    IOfferComparisonRepository comparisons, TimeProvider clock)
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

        await KeepIdentity(cv, cancellationToken);
        await imports.DeleteOfOwner(command.UserId, cancellationToken);
        await improvements.DeleteOfOwner(command.UserId, cancellationToken);
        await comparisons.DeleteOfOwner(command.UserId, cancellationToken);
        cv.Delete(clock.GetUtcNow());
        await globalCvs.Delete(cv, cancellationToken);
        return new DeleteGlobalCvResponse(IsDeleted: true);
    }

    private async Task KeepIdentity(GlobalCv cv, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var draft = await drafts.Find(cv.UserId, cancellationToken);
        if (draft is null)
        {
            draft = CvDraft.OfIdentity(cv.UserId, cv.Document.Identity, now);
        }
        else
        {
            draft.KeepOnly(cv.Document.Identity, now);
        }

        await drafts.Save(draft, cancellationToken);
    }
}