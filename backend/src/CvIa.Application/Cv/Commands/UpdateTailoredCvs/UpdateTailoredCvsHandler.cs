using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.UpdateTailoredCvs;

/// <summary>
/// UC-067 R2, R3 : chaque CV choisi reçoit les ajouts et changements du CV global (<see cref="TailoredCvRules.Refresh"/>), une version, et
/// son score est à recalculer (UC-094). Un lien ajouté que
/// l'offre demande est allumé (UC-108 R5). Un CV absent ou d'un autre compte : 404, rien n'est écrit. Un CV encore en génération ou déjà à jour : ignoré.
/// </summary>
public sealed class UpdateTailoredCvsHandler(ITailoredCvRepository tailoredCvs, IGlobalCvRepository globalCvs, IQueryDispatcher queries)
    : ICommandHandler<UpdateTailoredCvsCommand, UpdateTailoredCvsResponse>
{
    public async Task<UpdateTailoredCvsResponse> Handle(UpdateTailoredCvsCommand command, CancellationToken cancellationToken)
    {
        var global = await globalCvs.FindOfOwner(command.UserId, cancellationToken) ?? throw new GlobalCvNotFound();
        var updated = 0;
        foreach (var id in command.TailoredCvIds.Distinct())
        {
            var cv = await tailoredCvs.FindOfOwner(command.UserId, id, cancellationToken) ?? throw new TailoredCvNotFound();
            if (cv.Content is not { } content || !TailoredCvRules.NeedsRefresh(global.Document, content.Document, content.Source?.Original))
            {
                continue;
            }

            // UC-108 R5 : les demandes de l'offre ne servent que si un lien peut arriver éteint ; une traduction ne vise aucune offre.
            var askedSites = cv.OfferId is { } offerId && global.Document.Links.Any(link => !link.OnCv)
                ? (await OfferSheets.SheetOf(queries, command.UserId, offerId, cancellationToken)).AskedSites
                : null;
            cv.Refresh(global.Document, askedSites);
            await tailoredCvs.Save(cv, cancellationToken);
            updated++;
        }

        return new UpdateTailoredCvsResponse(updated);
    }
}