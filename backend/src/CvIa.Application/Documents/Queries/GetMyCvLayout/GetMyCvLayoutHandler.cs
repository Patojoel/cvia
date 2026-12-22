using CvIa.Application.Shared;
using CvIa.Domain.Documents;

namespace CvIa.Application.Documents.Queries.GetMyCvLayout;

/// <summary>Sans choix enregistré : le premier modèle et le format du pays, photo affichée (R2, R3).</summary>
public sealed class GetMyCvLayoutHandler(IQueryDispatcher queries, IDocumentCountryReader countries, ICvLayoutReader layouts)
    : IQueryHandler<GetMyCvLayoutQuery, CvLayoutReadModel>
{
    public async Task<CvLayoutReadModel> Handle(GetMyCvLayoutQuery query, CancellationToken cancellationToken)
    {
        var country = await DocumentCountries.OfUser(query.UserId, queries, countries, cancellationToken);
        var saved = await layouts.Find(query.UserId, cancellationToken);
        var template = saved is not null && country.Templates.Contains(saved.Template) ? saved.Template : country.Templates[0];
        return new CvLayoutReadModel(
            template,
            saved?.Format ?? country.DefaultFormat,
            saved?.ShowPhoto ?? true,
            country.Templates,
            CvFormats.All,
            country.DefaultFormat,
            IsSaved: saved is not null);
    }
}