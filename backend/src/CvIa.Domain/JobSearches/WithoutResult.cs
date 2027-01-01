namespace CvIa.Domain.JobSearches;

/// <summary>Une recherche qui n'a rien donné, et le compte qui l'a faite.</summary>
public sealed record SearchWithoutResult(Guid UserId, string CountryCode, string Job, string Town, DateOnly Day);

/// <summary>
/// UC-122 R5 : les recherches sans résultat par pays, métier et ville. Un métier ou une ville vides valent « Autres ».
/// </summary>
/// <param name="CountryCode">Code du pays.</param>
/// <param name="Job">Le métier écrit ; vide pour « Autres ».</param>
/// <param name="Town">La ville écrite ; `""` pour tout le pays, vide pour « Autres ».</param>
/// <param name="Count">Le nombre de recherches.</param>
public sealed record WithoutResult(string CountryCode, string? Job, string? Town, int Count)
{
    /// <summary>Un champ libre peut contenir un nom : moins de comptes que cela, il n'est pas montré.</summary>
    public const int AccountsToName = 3;

    public const int MaxLines = 50;

    public static IReadOnlyList<WithoutResult> Summarize(IEnumerable<SearchWithoutResult> searches)
    {
        ArgumentNullException.ThrowIfNull(searches);
        // Les deux journaux écrivent pareil, et la même recherche du même compte le même jour compte une fois. « Partout » n'a pas de
        // pays : hors de ce tableau.
        var seen = new HashSet<(Guid, string, string, string, DateOnly)>();
        foreach (var search in searches)
        {
            if (search.CountryCode.Length > 0 && EmptySearch.Of(search.CountryCode, search.Job, search.Town) is { } written)
            {
                seen.Add((search.UserId, written.CountryCode, written.Job, written.Town, search.Day));
            }
        }

        // Le métier et la ville se jugent chacun pour soi.
        var jobs = Named(seen.Select(s => (s.Item2, s.Item3, s.Item1)));
        var towns = Named(seen.Select(s => (s.Item2, s.Item4, s.Item1)));
        return
        [
            .. seen
                .GroupBy(s => (
                    Country: s.Item2,
                    Job: jobs.Contains((s.Item2, s.Item3)) ? s.Item3 : null,
                    Town: s.Item4.Length == 0 || towns.Contains((s.Item2, s.Item4)) ? s.Item4 : null))
                .Select(group => new WithoutResult(group.Key.Country, group.Key.Job, group.Key.Town, group.Count()))
                .OrderByDescending(line => line.Count)
                .ThenBy(line => line.CountryCode, StringComparer.Ordinal)
                .ThenBy(line => line.Job, StringComparer.Ordinal)
                .ThenBy(line => line.Town, StringComparer.Ordinal)
                .Take(MaxLines),
        ];
    }

    private static HashSet<(string Country, string Text)> Named(IEnumerable<(string Country, string Text, Guid UserId)> written) =>
    [
        .. written.Distinct()
            .GroupBy(w => (w.Country, w.Text))
            .Where(accounts => accounts.Count() >= AccountsToName)
            .Select(accounts => accounts.Key),
    ];
}