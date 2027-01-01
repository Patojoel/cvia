using System.Text.RegularExpressions;

namespace CvIa.Domain.JobCatalog;

/// <summary>
/// UC-121 R2 : le métier d'un titre. Seule la tête compte, c'est-à-dire ce qui précède une virgule, un tiret, une parenthèse, « avec »,
/// « pour », « with » ou « for » ; le plus long nom connu au début de cette tête donne les codes.
/// </summary>
public static partial class TradeFinder
{
    private const int MaxTitle = 300;

    // Le nom le plus long des données de départ a 11 mots.
    private const int MaxNameWords = 12;

    private static readonly HashSet<string> Noise = ["senior", "junior", "urgent", "urgente"];

    // « Chef » seul est un cuisinier ; « chef de… » est un responsable, qu'on ne devine pas.
    private static readonly HashSet<string> AfterAManager = ["de", "du", "d", "of"];

    /// <summary>Les noms à chercher, le plus long d'abord.</summary>
    public static IReadOnlyList<string> Keys(string? title)
    {
        var head = Head(title);
        var keys = new List<string>();
        for (var length = Math.Min(head.Count, MaxNameWords); length > 0; length--)
        {
            if (length == 1 && head is ["chef", var next, ..] && AfterAManager.Contains(next))
            {
                continue;
            }

            keys.Add(string.Join(' ', head.Take(length)));
        }

        return keys;
    }

    /// <summary>
    /// Un nom appris de l'IA ne vaut que pour la tête entière : « directeur », rangé une fois de travers, nommerait sinon tous les
    /// « directeur financier » à venir.
    /// </summary>
    /// <returns>De zéro à trois codes.</returns>
    public static IReadOnlyList<string> Find(string? title, IReadOnlyDictionary<string, KnownTradeName> names) =>
        Known(title, names) is { } known ? [.. known.TradeCodes.Order(StringComparer.Ordinal).Take(TradeNames.MaxTradesPerName)] : [];

    /// <summary>Le nom qui donne les codes, ou <c>null</c>.</summary>
    public static KnownTradeName? Known(string? title, IReadOnlyDictionary<string, KnownTradeName> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        var keys = Keys(title);
        for (var i = 0; i < keys.Count; i++)
        {
            if (names.TryGetValue(keys[i], out var known) && (i == 0 || !known.IsLearnt))
            {
                return known;
            }
        }

        return null;
    }

    private static List<string> Head(string? title)
    {
        var bounded = title is { Length: > MaxTitle } ? title[..MaxTitle] : title;
        // Un premier morceau fait seulement de « Urgent » ne dit rien : on passe au suivant.
        var isAfterLeadIn = false;
        foreach (var part in Separators().Split(CatalogWords.WithoutGender(bounded)))
        {
            (var words, isAfterLeadIn) = AnnouncementLeadIns.Strip(
                [.. CatalogWords.Of(part).Where(word => !Noise.Contains(word))], isAfterLeadIn);
            if (words.Count > 0)
            {
                return [.. words];
            }
        }

        return [];
    }

    // Un trait d'union dans un mot (« aide-soignant ») n'est pas un tiret : il faut un espace d'un côté.
    [GeneratedRegex(@"[,(\[|–—]|\s-|-\s|\b(?:avec|pour|with|for)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Separators();
}