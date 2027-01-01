using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CvIa.Domain.Cv;

/// <summary>
/// Les contrôles communs aux textes écrits par l'assistant qui partent chez un tiers (lettre, message, traduction, portfolio) : ce qu'un
/// texte peut cacher ou ajouter sans que <see cref="CvFacts.AddsNumbers"/> le voie.
/// </summary>
internal static partial class WrittenTexts
{
    /// <summary>Les mots d'un même niveau de diplôme, dans les deux langues : « Licence » peut devenir « Bachelor », jamais « Master ».</summary>
    private static readonly string[][] DiplomaLevels =
    [
        ["doctorat", "doctorate", "docteur", "doctor", "phd"],
        ["master", "masters", "mastere", "maitrise", "maitre", "msc", "mba", "dea", "dess"],
        ["ingenieur", "ingenieure", "ingenierie", "engineer", "engineering"],
        ["licence", "licencie", "licenciee", "bachelor", "bachelors", "bsc", "license"],
        ["bts", "dut", "hnd", "deug"],
        ["baccalaureat", "bac", "probatoire", "gce"],
    ];

    /// <summary>Langues, nationalités, pays, mois et jours : l'anglais leur met une majuscule, ce ne sont pas des noms inventés.</summary>
    private static readonly HashSet<string> CommonCapitals = new(StringComparer.Ordinal)
    {
        "i", "french", "english", "german", "spanish", "italian", "portuguese", "arabic", "chinese", "russian", "dutch", "pidgin", "swahili",
        "cameroonian", "ivorian", "senegalese", "nigerian", "ghanaian", "gabonese", "congolese", "chadian", "beninese", "togolese", "malian",
        "african", "european", "canadian", "american", "british", "francais", "francaise", "anglais", "camerounais", "camerounaise",
        "africain", "africaine", "europeen", "europeenne", "cameroon", "cameroun", "africa", "afrique", "europe", "ivory", "coast", "senegal",
        "nigeria", "ghana", "gabon", "chad", "tchad", "congo", "benin", "togo", "mali", "france", "canada", "germany", "allemagne", "state", "states",
        "etat", "ministry", "ministere", "january", "february", "march", "april", "may", "june", "july", "august", "september", "october",
        "november", "december", "monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday",
    };

    /// <summary>Un nombre en lettres et sa valeur, dans les deux langues, sans accents.</summary>
    private static readonly Dictionary<string, string> SpelledNumbers = new(StringComparer.Ordinal)
    {
        ["trois"] = "3",
        ["three"] = "3",
        ["quatre"] = "4",
        ["four"] = "4",
        ["cinq"] = "5",
        ["five"] = "5",
        ["six"] = "6",
        ["sept"] = "7",
        ["seven"] = "7",
        ["huit"] = "8",
        ["eight"] = "8",
        ["neuf"] = "9",
        ["nine"] = "9",
        ["dix"] = "10",
        ["ten"] = "10",
        ["dizaine"] = "10",
        ["dizaines"] = "10",
        ["onze"] = "11",
        ["eleven"] = "11",
        ["douze"] = "12",
        ["douzaine"] = "12",
        ["twelve"] = "12",
        ["dozen"] = "12",
        ["dozens"] = "12",
        ["quinze"] = "15",
        ["quinzaine"] = "15",
        ["fifteen"] = "15",
        ["vingt"] = "20",
        ["vingtaine"] = "20",
        ["twenty"] = "20",
        ["trente"] = "30",
        ["trentaine"] = "30",
        ["thirty"] = "30",
        ["quarante"] = "40",
        ["quarantaine"] = "40",
        ["forty"] = "40",
        ["cinquante"] = "50",
        ["cinquantaine"] = "50",
        ["fifty"] = "50",
        ["soixante"] = "60",
        ["soixantaine"] = "60",
        ["sixty"] = "60",
        ["seventy"] = "70",
        ["eighty"] = "80",
        ["ninety"] = "90",
        ["cent"] = "100",
        ["cents"] = "100",
        ["centaine"] = "100",
        ["centaines"] = "100",
        ["hundred"] = "100",
        ["hundreds"] = "100",
        ["mille"] = "1000",
        ["millier"] = "1000",
        ["milliers"] = "1000",
        ["thousand"] = "1000",
        ["thousands"] = "1000",
        ["million"] = "1000000",
        ["millions"] = "1000000",
    };

    /// <summary>
    /// Un lien, une adresse ou un numéro, même déguisé : « piege point com », « piege[.]com », lettres et points d'une autre écriture. Un
    /// chiffre d'une autre écriture est refusé aussi : aucun contrôle de nombre ne le verrait.
    /// </summary>
    public static bool HasContact(string text)
    {
        var plain = Normalized(text);
        return TailoringGuard.HasAddress(plain) || HasForeignDigits(plain) || Disguised().IsMatch(plain) || HasPhone(plain);
    }

    public static bool HasForeignDigits(string text) => text.Any(c => char.IsDigit(c) && !char.IsAsciiDigit(c));

    /// <summary>Six chiffres ou plus à la suite, espaces et tirets compris, sans compter les années (« 2019-2021 »).</summary>
    public static bool HasPhone(string text) => PhoneLike().IsMatch(YearLike().Replace(text, " an "));

    /// <summary>Le texte sans ses liens, adresses et longs numéros : pour citer le titre d'une annonce dans un message.</summary>
    public static string WithoutContacts(string text)
    {
        var plain = Normalized(text);
        if (!HasContact(plain))
        {
            return text.Trim();
        }

        // Les chiffres d'une autre écriture d'abord : retirés après, ils recolleraient un numéro qu'ils coupaient.
        plain = string.Concat(plain.Where(c => !char.IsDigit(c) || char.IsAsciiDigit(c)));
        plain = PhoneLike().Replace(TailoringGuard.RemoveAddresses(Disguised().Replace(plain, " ")), " ");
        return Spaces().Replace(EmptyBrackets().Replace(plain, " "), " ").Trim(' ', ',', ';', ':', '-', '(', '[', '/', '|');
    }

    /// <summary>Un niveau de diplôme que la source ne dit pas.</summary>
    public static bool AddsDiploma(string source, string written)
    {
        var known = Words(source);
        return DiplomaLevels.Any(level => level.Any(Words(written).Contains) && !level.Any(known.Contains));
    }

    public static bool IsDiplomaWord(string word) => DiplomaLevels.Any(level => level.Contains(Plain(word)));

    public static bool IsCommonCapital(string word) => CommonCapitals.Contains(Plain(word));

    /// <summary>« huit ans d'expérience », « twenty years », « une décennie » : une durée en lettres que la source ne dit d'aucune façon.</summary>
    public static bool AddsDuration(string source, string written) =>
        SpelledDuration().IsMatch(Plain(written)) && !SpelledDuration().IsMatch(Plain(source)) && !WrittenDuration().IsMatch(Plain(source));

    /// <summary>
    /// « trois cents clients » : un nombre en lettres que la source ne dit ni en lettres ni en chiffres. « Un » et « deux » passent : ce sont
    /// aussi des mots ordinaires.
    /// </summary>
    public static bool AddsSpelledNumber(string source, string written)
    {
        var known = Words(source);
        return Words(written).Any(word => SpelledNumbers.TryGetValue(word, out var value)
            && !known.Contains(value) && !known.Any(k => SpelledNumbers.TryGetValue(k, out var other) && other == value));
    }

    /// <summary>Les mots à majuscule au milieu d'une phrase, hors langues, pays et mois.</summary>
    public static IEnumerable<string> Names(string text) => Named().Matches(text).Select(match => match.Value).Where(word => !IsCommonCapital(word));

    public static HashSet<string> Words(string text) =>
        Word().Matches(Plain(text)).Select(match => match.Value).ToHashSet(StringComparer.Ordinal);

    /// <summary>Minuscules, sans accents.</summary>
    public static string Plain(string text)
    {
        var plain = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                plain.Append(char.ToLowerInvariant(c));
            }
        }

        return plain.ToString();
    }

    // Les lettres pleine chasse redeviennent ordinaires ; le point idéographique est un point.
    private static string Normalized(string text) => text.Normalize(NormalizationForm.FormKC).Replace('\u3002', '.');

    [GeneratedRegex(@"\S*[\[(]\s*(?:\.|dot|point|at|arobase)\s*[\])]\S*|\S+\s+(?:point|dot)\s+(?:com|net|org|info|biz|cm|ci|sn|fr|io|ly|co|me|app)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Disguised();

    [GeneratedRegex(@"(?:\+|00)?(?:[0-9][\s.\-()/]{0,2}){6,}")]
    private static partial Regex PhoneLike();

    [GeneratedRegex(@"(?<![0-9])(?:19|20)[0-9]{2}(?![0-9])")]
    private static partial Regex YearLike();

    [GeneratedRegex(@"\(\s*\w{0,12}\s*\)|\[\s*\]")]
    private static partial Regex EmptyBrackets();

    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"[\p{L}\p{Nd}]+")]
    private static partial Regex Word();

    [GeneratedRegex(@"(?<=[\p{L}\p{Nd},;()'’&-]\s*)(?<![\p{L}\p{Nd}])\p{Lu}[\p{L}\p{Nd}]+")]
    private static partial Regex Named();

    [GeneratedRegex(@"\b(?:une?|deux|trois|quatre|cinq|six|sept|huit|neuf|dix|onze|douze|quinze|vingt|trente|one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|fifteen|twenty|thirty|several|plusieurs|nombreuses)\s+(?:ans|annees|mois|years|months)\b|\b(?:dizaine|quinzaine|vingtaine) d'annees|\bdecennies?\b|\bdecades?\b")]
    private static partial Regex SpelledDuration();

    [GeneratedRegex(@"[0-9]+\s*(?:ans|annees|mois|years|months)\b")]
    private static partial Regex WrittenDuration();
}