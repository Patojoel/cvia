namespace CvIa.Domain.JobCatalog;

/// <summary>
/// UC-121 R2 : ce qu'un titre écrit avant le métier (« Nous recrutons », « Offre d'emploi », « We are hiring »), puis l'article ou le
/// nombre qui suit. Les mots sont déjà ceux de <see cref="CatalogWords"/>.
/// </summary>
internal static class AnnouncementLeadIns
{
    private static readonly IReadOnlyList<IReadOnlyList<string>> LeadIns =
    [
        .. new[]
        {
            "avis de recrutement", "offre d'emploi", "nous recrutons", "nous recherchons", "on recherche", "recrutement",
            "poste de", "poste d", "we are hiring", "we're hiring", "hiring", "wanted", "job vacancy", "vacancy", "recruitment of",
        }.Select(CatalogWords.Of),
    ];

    private static readonly HashSet<string> Connectors =
        ["de", "d", "un", "une", "des", "du", "le", "la", "l", "a", "an", "the", "of", "deux", "trois"];

    /// <param name="words">Les mots d'un titre, ou d'un de ses morceaux.</param>
    /// <param name="isAfterLeadIn">Vrai si un morceau précédent était une amorce : « Recrutement pour un comptable ».</param>
    public static (IReadOnlyList<string> Words, bool IsAfterLeadIn) Strip(IReadOnlyList<string> words, bool isAfterLeadIn = false)
    {
        var start = 0;
        while (start < words.Count)
        {
            if (LeadIns.FirstOrDefault(leadIn => words.Skip(start).Take(leadIn.Count).SequenceEqual(leadIn)) is { } found)
            {
                (start, isAfterLeadIn) = (start + found.Count, true);
            }
            else if (isAfterLeadIn && (Connectors.Contains(words[start]) || words[start].All(char.IsAsciiDigit)))
            {
                start++;
            }
            else
            {
                break;
            }
        }

        return (start == 0 ? words : [.. words.Skip(start)], isAfterLeadIn);
    }
}