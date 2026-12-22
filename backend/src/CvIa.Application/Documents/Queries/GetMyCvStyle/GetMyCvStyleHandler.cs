using CvIa.Application.Shared;
using CvIa.Domain.Documents;

namespace CvIa.Application.Documents.Queries.GetMyCvStyle;

/// <summary>Sans choix enregistré : les réglages des modèles (R6).</summary>
public sealed class GetMyCvStyleHandler(ICvStyleReader styles) : IQueryHandler<GetMyCvStyleQuery, CvStyleReadModel>
{
    public async Task<CvStyleReadModel> Handle(GetMyCvStyleQuery query, CancellationToken cancellationToken)
    {
        var saved = await styles.Find(query.UserId, cancellationToken);
        var style = saved ?? CvStyleSettings.Default;
        return new CvStyleReadModel(
            style.Font, style.TextSize, style.Spacing, style.PhotoShape, style.Accent, style.TextColor, style.Background, IsSaved: saved is not null);
    }
}