using System.Text.RegularExpressions;

namespace CvIa.Domain.Cv;

/// <summary>
/// UC-069 : un modèle rend parfois un texte sans ses accents (« Dveloppeur » pour « Développeur »). Un tel texte ne va jamais dans un CV.
/// </summary>
public static partial class LostCharacters
{
    // Un texte français de cette longueur a toujours au moins un accent.
    private const int LongFrench = 120;

    public static bool In(string source, string written)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(written);
        var known = Words(source);
        var damaged = known.Select(word => string.Concat(word.Where(char.IsAscii))).Where(word => word.Length > 2 && !known.Contains(word)).ToHashSet(StringComparer.Ordinal);
        // « mis  jour » : le « à » a disparu entre deux espaces.
        return HoleBetweenWords().IsMatch(written) || Words(written).Any(damaged.Contains);
    }

    /// <summary>« Francais », « equipe » : un long texte demandé en français, sans un seul accent.</summary>
    public static bool HasNoAccents(string written)
    {
        ArgumentNullException.ThrowIfNull(written);
        return written.Length >= LongFrench && !written.Any(c => char.IsLetter(c) && !char.IsAscii(c));
    }

    private static HashSet<string> Words(string text) =>
        Word().Matches(text).Select(match => match.Value.ToLowerInvariant()).ToHashSet(StringComparer.Ordinal);

    [GeneratedRegex(@"\p{L}+")]
    private static partial Regex Word();

    [GeneratedRegex(@"\p{L}  \p{L}")]
    private static partial Regex HoleBetweenWords();
}