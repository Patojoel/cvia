using System.Security.Cryptography;
using System.Text;

namespace CvIa.Domain.JobCatalog;

/// <summary>Les mots sous lesquels une annonce se cherche. La nuit les écrit, la recherche les demandera avec les mêmes fonctions.</summary>
public static class CatalogSearchWords
{
    public static string Trade(string code) => $"trade:{code}";

    public static string Word(string word) => $"word:{word}";

    public static string Contract(string contractType) => $"contract:{contractType}";

    /// <returns><c>null</c> quand le lieu ne dit aucune ville.</returns>
    public static string? Town(string location) => PostingFingerprint.Town(location) is { Length: > 0 } town ? $"town:{town}" : null;

    /// <summary>
    /// UC-120 R9 : la même clé pour une annonce et sa traduction, faite de l'employeur, de la ville et du jour. <c>null</c> s'il en manque
    /// un.
    /// </summary>
    public static string? Same(string company, string location, DateOnly? day) =>
        PostingFingerprint.Employer(company) is { Length: > 0 } employer && PostingFingerprint.Town(location) is { Length: > 0 } town
            && day is { } date
            ? "same:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{employer}|{town}|{date:yyyy-MM-dd}")))[..32]
            : null;

    public static IReadOnlyList<string> Of(string title, string location, IReadOnlyList<string> tradeCodes)
    {
        ArgumentNullException.ThrowIfNull(tradeCodes);
        // La tête du titre : le même découpage que pour trouver le métier.
        var head = TradeFinder.Keys(title) is [var longest, ..] ? longest.Split(' ') : [];
        var town = Town(location);
        return [.. tradeCodes.Select(Trade).Concat(head.Select(Word)).Concat(town is null ? [] : [town]).Distinct()];
    }
}