using CvIa.Application.Documents.Queries.GetMyCvLayout;
using CvIa.Application.Shared;
using CvIa.Domain.Documents;

namespace CvIa.Application.Documents.Commands.SaveCvLayout;

/// <summary>Un modèle non proposé dans le pays du compte, ou un format inconnu, est refusé (422).</summary>
public sealed class SaveCvLayoutHandler(
    ICvLayoutRepository layouts, IQueryDispatcher queries, IDocumentCountryReader countries, TimeProvider clock)
    : ICommandHandler<SaveCvLayoutCommand, SaveCvLayoutResponse>
{
    public async Task<SaveCvLayoutResponse> Handle(SaveCvLayoutCommand command, CancellationToken cancellationToken)
    {
        var country = await DocumentCountries.OfUser(command.UserId, queries, countries, cancellationToken);
        var layout = await layouts.Find(command.UserId, cancellationToken);
        if (layout is null)
        {
            layout = CvLayout.Choose(command.UserId, command.Template, command.Format, command.ShowPhoto, [.. country.Templates], clock.GetUtcNow());
        }
        else
        {
            layout.Change(command.Template, command.Format, command.ShowPhoto, [.. country.Templates], clock.GetUtcNow());
        }

        await layouts.Save(layout, cancellationToken);
        return new SaveCvLayoutResponse(layout.Template, layout.Format, layout.ShowPhoto);
    }
}