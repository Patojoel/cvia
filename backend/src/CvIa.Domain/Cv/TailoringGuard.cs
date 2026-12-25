using System.Text.RegularExpressions;

namespace CvIa.Domain.Cv;

/// <summary>
/// UC-069 R4 : ce qu'une ligne écrite n'a pas le droit d'ajouter à sa source : un nombre, une adresse, un sigle, un nom d'outil ou un nom propre absent du CV,
/// une demande de l'offre que le candidat n'a pas confirmée. Le sens fin est relu à part (R5).
/// </summary>
internal sealed partial class TailoringGuard(string cvText, IReadOnlyList<string> absentDemands, string offerTitle, bool isTranslated)
{
    private static readonly string[][] TranslatedAcronyms =
        [["tva", "vat"], ["rh", "hr"], ["pme", "sme"], ["ia", "ai"], ["ong", "ngo"], ["cv", "cvs"]];

    private readonly HashSet<string> _known = Tokens(cvText).Select(token => token.ToLowerInvariant()).ToHashSet(StringComparer.Ordinal);
    private readonly HashSet<string> _offerWords = Tokens(offerTitle).Select(token => token.ToLowerInvariant()).ToHashSet(StringComparer.Ordinal);

    /// <summary>Une phrase (mission, résumé) : comme <see cref="Allows"/>, sans nom propre inconnu (« ex-Orange », « master de Harvard »).</summary>
    public bool AllowsSentence(string source, string written, int max) =>
        Allows(source, written, max) && (isTranslated || !NamesSomethingUnknown(written));

    /// <summary>Le titre visé : les mots de l'intitulé de l'offre et du CV, sans nom propre inconnu.</summary>
    public bool AllowsHeadline(string position, string written) =>
        written.Length is > 0 and <= CvDocumentRules.ShortText
        && !HasAddress(written)
        && !CvFacts.AddsNumbers(position, written)
        && (isTranslated || !NamesSomethingUnknown(written));

    public bool Allows(string source, string written, int max) =>
        written.Length > 0
        && written.Length <= max
        && !CvFacts.AddsNumbers(source, written)
        && Address().Matches(written).All(address => source.Contains(address.Value, StringComparison.OrdinalIgnoreCase))
        && Tokens(written).Where(IsName).All(IsKnown)
        && !absentDemands.Any(demand => Mentions(written, demand) && !Mentions(source, demand));

    /// <summary>
    /// UC-069 R4 : « Aide à la mise à jour » ne devient pas « Mise à jour ». Le candidat a seulement aidé, la ligne écrite doit le dire aussi.
    /// </summary>
    public static bool ClaimsAloneWhatWasHelped(string source, string written) => Help().IsMatch(source) && !Help().IsMatch(written);

    /// <summary>Un lien ou une adresse e-mail.</summary>
    public static bool HasAddress(string text) => Address().IsMatch(text);

    public static string RemoveAddresses(string text) => Address().Replace(text, " ");

    /// <summary>Un lien ou une adresse absents de la source.</summary>
    public static bool AddsAddress(string source, string text) =>
        Address().Matches(text).Any(address => !source.Contains(address.Value, StringComparison.OrdinalIgnoreCase));

    /// <summary>Les sigles et noms d'outils (« SAP », « GitHub », « C# ») absents de ces mots, sigles traduits compris (« TVA », « VAT »).</summary>
    public static IEnumerable<string> UnknownTools(IReadOnlySet<string> known, string text) => Tokens(text).Where(IsName).Where(token =>
    {
        var word = token.ToLowerInvariant();
        return !known.Contains(word) && !TranslatedAcronyms.Any(pair => pair.Contains(word) && pair.Any(known.Contains));
    });

    public static HashSet<string> WordsOf(string text) => Tokens(text).Select(token => token.ToLowerInvariant()).ToHashSet(StringComparer.Ordinal);

    // Un mot à majuscule hors début de phrase est un nom : il vient du CV ou de l'intitulé de l'offre.
    private bool NamesSomethingUnknown(string written) => Named().Matches(written)
        .Any(match => !_known.Contains(match.Value.ToLowerInvariant()) && !_offerWords.Contains(match.Value.ToLowerInvariant()));

    private bool IsKnown(string token)
    {
        var word = token.ToLowerInvariant();
        return _known.Contains(word) || TranslatedAcronyms.Any(pair => pair.Contains(word) && pair.Any(_known.Contains));
    }

    // « SAP », « GitHub », « C# » : au moins deux majuscules, ou un signe de langage informatique.
    private static bool IsName(string token) => token.Count(char.IsUpper) >= 2 || token.EndsWith('#') || token.EndsWith('+');

    public static bool Mentions(string text, string demand)
    {
        var words = CvWords.Of(text).ToHashSet(StringComparer.Ordinal);
        var wanted = CvWords.Of(demand).Where(word => word.Length > 1).ToList();
        return wanted.Count > 0 && wanted.All(words.Contains);
    }

    private static IEnumerable<string> Tokens(string text) => Token().Matches(text).Select(match => match.Value);

    [GeneratedRegex(@"\b(?:aid(?:e|er|é|és|ée|ais|ait|ant) (?:à|a|aux?|pour|sur)\b|aid(?:er|é|ais|ait)\b|particip|contribu|help(?:ed|ing)?\b|assist(?:er|é|ed|ing) |occasion)", RegexOptions.IgnoreCase)]
    private static partial Regex Help();

    [GeneratedRegex(@"[\p{L}\p{Nd}]+[+#]*")]
    private static partial Regex Token();

    [GeneratedRegex(@"(?<=[\p{L}\p{Nd},;()'’-]\s*)\b\p{Lu}[\p{L}\p{Nd}]+")]
    private static partial Regex Named();

    // Tout « mot.ext », sauf les noms d'outils qui s'écrivent ainsi.
    [GeneratedRegex(@"\S*://\S*|\bwww\.\S*|\S*@\S*|\b(?!(?:asp|ado|vb)\.net\b|[a-z]+\.js\b)[\p{L}\p{Nd}-]+\.\p{L}{2,}\b(?:/\S*)?", RegexOptions.IgnoreCase)]
    private static partial Regex Address();
}