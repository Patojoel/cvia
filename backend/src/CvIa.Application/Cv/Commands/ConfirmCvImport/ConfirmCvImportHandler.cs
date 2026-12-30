using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.ConfirmCvImport;

/// <summary>L'import doit être à ce compte (404 sinon) ; un seul CV global (R1) ; un brouillon de parcours devient inutile et s'efface.</summary>
public sealed class ConfirmCvImportHandler(
    ICvImportRepository imports, IGlobalCvRepository globalCvs, ICvDraftRepository drafts, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<ConfirmCvImportCommand, ConfirmCvImportResponse>
{
    public async Task<ConfirmCvImportResponse> Handle(ConfirmCvImportCommand command, CancellationToken cancellationToken)
    {
        var import = await imports.Find(command.UserId, command.ImportId, cancellationToken) ?? throw new CvImportNotFound();
        if (await globalCvs.Exists(command.UserId, cancellationToken))
        {
            throw new GlobalCvExists();
        }

        var cv = GlobalCv.Create(ids.NewId(), command.UserId, command.Document.KeepingLinksOf(import.Document), clock.GetUtcNow());
        await globalCvs.Save(cv, cancellationToken);
        await drafts.Delete(command.UserId, cancellationToken);
        return new ConfirmCvImportResponse(cv.Id, cv.Version);
    }
}