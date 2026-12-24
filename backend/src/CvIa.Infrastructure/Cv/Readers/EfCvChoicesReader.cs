using CvIa.Application.Cv.Queries.GetMyCvChoices;
using CvIa.Infrastructure.Cv.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Cv.Readers;

/// <summary>
/// Deux lectures d'une table chacune, par la clé primaire (UC-039). Données de référence : pas de filtre par utilisateur, le pays vient du
/// compte du jeton (R7).
/// </summary>
internal sealed class EfCvChoicesReader(CvIaDbContext db) : ICvChoicesReader
{
    public async Task<CvChoicesReadModel> ForCountry(string countryCode, string language, CancellationToken cancellationToken)
    {
        var occupations = await db.Occupations.AsNoTracking()
            .Where(o => o.CountryCode == countryCode && o.Language == language)
            .OrderBy(o => o.Position)
            .Select(o => new OccupationReadModel(o.Title, o.FeminineTitle, o.Tasks, o.Skills))
            .ToListAsync(cancellationToken);
        var lists = await db.CvChoiceLists.AsNoTracking()
            .Where(c => c.CountryCode == countryCode && c.Language == language)
            .ToDictionaryAsync(c => c.Kind, c => c.Choices, cancellationToken);

        return new CvChoicesReadModel(
            occupations,
            lists.GetValueOrDefault(CvChoiceListRecordConfiguration.Cities, []),
            lists.GetValueOrDefault(CvChoiceListRecordConfiguration.Degrees, []),
            lists.GetValueOrDefault(CvChoiceListRecordConfiguration.Languages, []));
    }
}