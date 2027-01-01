namespace CvIa.Domain.JobCatalog;

/// <summary>Un métier de la liste fermée.</summary>
public sealed record Trade(string Code, string NameFr, string NameEn);

/// <summary>Un nom courant d'un métier, sous sa forme normalisée.</summary>
public sealed record TradeName(string Key, string TradeCode);

/// <summary>Un métier et ses noms, tels que les données de départ les écrivent.</summary>
public sealed record TradeSeed(string Code, string NameFr, string NameEn, IReadOnlyList<string> Names);

/// <summary>
/// Les métiers d'un nom connu. <c>IsLearnt</c> : rangé par l'IA, pas par les données de départ ; il ne vaut que pour un titre entier.
/// </summary>
public sealed record KnownTradeName(IReadOnlyList<string> TradeCodes, bool IsLearnt = false);

public static class TradeNames
{
    public const int MaxTradesPerName = 3;

    /// <summary>Les clés des données de départ : sans doublon, et trois métiers au plus par nom, les premiers dans l'ordre des codes.</summary>
    public static IReadOnlyList<TradeName> Of(IEnumerable<TradeSeed> seeds) =>
        [.. seeds
            .SelectMany(seed => seed.Names.Select(name => new TradeName(string.Join(' ', CatalogWords.Of(name)), seed.Code)))
            .Where(name => name.Key.Length > 0)
            .Distinct()
            .GroupBy(name => name.Key, StringComparer.Ordinal)
            .SelectMany(same => same.OrderBy(name => name.TradeCode, StringComparer.Ordinal).Take(MaxTradesPerName))];
}