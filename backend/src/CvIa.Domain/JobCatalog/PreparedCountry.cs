using CvIa.Domain.JobCatalog.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.JobCatalog;

/// <summary>Ce qu'un import a fait : les sources nouvelles et les lignes laissées de côté (R3).</summary>
public sealed record SourceImport(IReadOnlyList<JobSource> Added, int Known, int WithoutAddress);

/// <summary>UC-119 : un pays dont on prépare les sources (clé : son code). Il devient prêt au seuil (R12).</summary>
public sealed class PreparedCountry : Aggregate
{
    private PreparedCountry(string countryCode, int position) => (CountryCode, Position) = (countryCode, position);

    private PreparedCountry(string countryCode, int position, DateTimeOffset? readySince)
        : base(version: 0)
        => (CountryCode, Position, ReadySince) = (countryCode, position, readySince);

    public string CountryCode { get; }

    /// <summary>L'ordre de passage de nuit (UC-120 R1).</summary>
    public int Position { get; }

    public DateTimeOffset? ReadySince { get; private set; }

    /// <summary>
    /// UC-119 R12 : prêt au seuil de sources actives et d'annonces ouvertes, puis tant qu'il reste une annonce ouverte.
    /// </summary>
    /// <returns><c>false</c> si rien ne change.</returns>
    public bool Assess(int activeSources, int openPostings, int minSources, int minPostings, DateTimeOffset at)
    {
        var isReady = ReadySince is null
            ? activeSources >= minSources && openPostings >= minPostings
            : openPostings > 0;
        if (isReady == (ReadySince is not null))
        {
            return false;
        }

        ReadySince = isReady ? at : null;
        return true;
    }

    public static PreparedCountry Prepare(string countryCode, int position) =>
        CountryNames.IsCountry(countryCode) ? new(countryCode, position) : throw new JobSourceCountryUnknown();

    public static PreparedCountry Restore(string countryCode, int position, DateTimeOffset? readySince) =>
        new(countryCode, position, readySince);

    /// <summary>
    /// UC-119 R2 à R5 : la liste entière est refusée ou entièrement lue. Une source déjà connue n'est pas touchée.
    /// </summary>
    public SourceImport Import(
        IReadOnlyList<SourceListRow> rows,
        IReadOnlySet<string> knownSiteKeys,
        bool isCountryConfirmed,
        Guid? actorId,
        Func<Guid> newId,
        DateTimeOffset at)
    {
        if (rows.Count is 0 or > JobSourceList.MaxRows)
        {
            throw new JobSourceListInvalid();
        }

        ThrowIfNotThisCountry(rows, isCountryConfirmed);

        var seen = new HashSet<string>(knownSiteKeys, StringComparer.Ordinal);
        var added = new List<JobSource>();
        var known = 0;
        var withoutAddress = 0;
        foreach (var row in rows)
        {
            if (SiteAddress.TryParse(row.SiteUrl) is not { } site)
            {
                withoutAddress++;
            }
            else if (!seen.Add(site.Key))
            {
                known++;
            }
            else
            {
                added.Add(JobSource.Import(newId(), newId(), CountryCode, site, row, actorId, at));
            }
        }

        Record(new JobSourcesImported(CountryCode, actorId, added.Count, known, withoutAddress, at));
        return new SourceImport(added, known, withoutAddress);
    }

    // Une ligne d'un autre pays refuse tout, confirmation ou non ; la confirmation ne vaut que pour les lignes muettes.
    private void ThrowIfNotThisCountry(IReadOnlyList<SourceListRow> rows, bool isCountryConfirmed)
    {
        var isUnsaid = false;
        foreach (var row in rows)
        {
            var code = SourceText.Clean(row.CountryCode, 100);
            var named = SourceText.Clean(row.CountryName, 100) is { } name ? CountryNames.CodeOf(name) : null;
            if (code is not null ? !string.Equals(code, CountryCode, StringComparison.OrdinalIgnoreCase) : named is not null && named != CountryCode)
            {
                throw new JobSourceListWrongCountry();
            }

            if (code is null && named is null)
            {
                // Un nom inconnu, pour un pays dont nous connaissons les noms, est celui d'un autre pays.
                if (SourceText.Clean(row.CountryName, 100) is not null && CountryNames.Knows(CountryCode))
                {
                    throw new JobSourceListWrongCountry();
                }

                isUnsaid = true;
            }
        }

        if (isUnsaid && !isCountryConfirmed)
        {
            throw new JobSourceListCountryUnsaid();
        }
    }
}