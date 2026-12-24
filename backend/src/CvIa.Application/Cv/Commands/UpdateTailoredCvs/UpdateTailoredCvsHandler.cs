using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.Application.Cv.Commands.UpdateTailoredCvs;

/// <summary>
/// UC-067 R2, R3 : chaque CV choisi reçoit les ajouts et changements du CV global (<see cref="TailoredCvRules.Refresh"/>), une version et
/// un score recalculé. Un CV absent ou d'un autre compte : 404, rien n'est écrit. Un CV encore en génération ou déjà à jour : ignoré.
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

            var document = TailoredCvRules.Refresh(global.Document, content.Document, content.Source?.Original);
            cv.Refresh(global.Document, await TailoredCvScores.Of(queries, command.UserId, cv.OfferId, document, cancellationToken));
            await tailoredCvs.Save(cv, cancellationToken);
            updated++;
        }

        return new UpdateTailoredCvsResponse(updated);
    }
}