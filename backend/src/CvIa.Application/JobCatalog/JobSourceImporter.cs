using CvIa.Application.Shared;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog;

/// <summary>Ajoute au pays les sources d'une liste, pour l'import d'un fichier comme pour la démonstration.</summary>
public sealed class JobSourceImporter(
    IPreparedCountryRepository countries, IJobSourceRepository sources, IIdGenerator ids, TimeProvider clock)
{
    public async Task<SourceImport> Import(
        string countryCode, IReadOnlyList<SourceListRow> rows, bool isCountryConfirmed, Guid? actorId, CancellationToken cancellationToken)
    {
        var country = await countries.Find(countryCode, cancellationToken)
            ?? PreparedCountry.Prepare(countryCode, await countries.NextPosition(cancellationToken));
        var known = await sources.SiteKeys(countryCode, cancellationToken);

        var import = country.Import(rows, known, isCountryConfirmed, actorId, ids.NewId, clock.GetUtcNow());

        await countries.Save(country, cancellationToken);
        await sources.Add(import.Added, cancellationToken);
        return import;
    }
}