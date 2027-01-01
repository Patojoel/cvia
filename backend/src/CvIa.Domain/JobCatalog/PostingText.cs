using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CvIa.Domain.JobCatalog;

/// <summary>Le texte d'une page d'annonce : le comparer, et en ôter les adresses web et les contacts.</summary>
public static partial class PostingText
{
    /// <summary>Minuscules, sans accents, chiffres de 0 à 9 quel que soit l'alphabet, une seule espace entre les mots.</summary>
    public static string Plain(string? text)
    {
        var plain = new StringBuilder();
        foreach (var c in (text ?? "").Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsWhiteSpace(c))
            {
                if (plain.Length > 0 && plain[^1] != ' ')
                {
                    plain.Append(' ');
                }
            }
            else
            {
                plain.Append(c == '’' ? '\''
                    : char.IsDigit(c) ? (char)('0' + CharUnicodeInfo.GetDecimalDigitValue(c))
                    : char.ToLowerInvariant(c));
            }
        }

        return plain.ToString().TrimEnd();
    }

    /// <summary>Vrai si la page écrit une adresse e-mail, un numéro de téléphone ou un lien de messagerie.</summary>
    public static bool HasContact(string text) =>
        Email().IsMatch(text) || Messaging().IsMatch(text) || Phone().Matches(text).Any(match => IsPhone(text, match));

    /// <summary>Sans adresse web, lien de messagerie, adresse e-mail ni numéro de téléphone.</summary>
    public static string Scrub(string text)
    {
        // L'adresse e-mail d'abord : son domaine seul serait pris pour une adresse web, et ce qui précède le « @ » resterait.
        var clean = Web().Replace(
            Messaging().Replace(Email().Replace(text, " "), " "), match => Technology().IsMatch(match.Value) ? match.Value : " ");
        return Phone().Replace(clean, match => IsPhone(clean, match) ? " " : match.Value);
    }

    // Un montant (« 250 000 - 300 000 FCFA »), une date et des années ne sont pas des numéros.
    private static bool IsPhone(string text, Match match)
    {
        if (match.Value.Contains('+', StringComparison.Ordinal) || char.IsLetter(match.Value[0]))
        {
            return true;
        }

        if (Day().IsMatch(match.Value))
        {
            return false;
        }

        var after = Plain(text[(match.Index + match.Length)..Math.Min(text.Length, match.Index + match.Length + 10)]);
        var before = Plain(text[Math.Max(0, match.Index - 16)..match.Index]);
        // Une monnaie juste avant le numéro, mais après un autre nombre, est celle de ce nombre-là : « 200 000 FCFA 699123456 ».
        return !Currency().IsMatch(after) && !(Currency().IsMatch(before) && !PreviousAmount().IsMatch(before));
    }

    [GeneratedRegex(
        @"(?:\b(?:https?|ftp)://|\bwww\.|\bmailto:)\S+|\b(?:[a-z0-9-]+\.)+(?:com|net|org|info|cm|ca|ci|sn|io|co|fr|biz|jobs|test|ng|gh|cd|cg|td|bf|bj|tg|ke|za|africa|online|xyz)\b(?:/\S*)?|\b(?:[a-z0-9-]+\.)+[a-z]{2,24}/\S+",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Web();

    // « ASP.NET » ou « Node.js/React » dans un titre : un outil, pas une adresse.
    [GeneratedRegex(@"^(?:(?:asp|vb|ado|ml)\.net|[a-z0-9-]+\.js)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking,
        matchTimeoutMilliseconds: 2000)]
    private static partial Regex Technology();

    [GeneratedRegex(@"\b(?:t|wa|telegram)\.me/\S*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking,
        matchTimeoutMilliseconds: 2000)]
    private static partial Regex Messaging();

    // Lettres accentuées, « @ » et point entourés d'espaces ou en toutes lettres, « [arobase] » : écrit pour échapper à une recherche.
    [GeneratedRegex(
        @"[\p{L}\p{N}._%+-]{1,64} ?(?:@|\(at\)|\[at\]|\(arobase\)|\[arobase\]| arobase) ?[\p{L}\p{N}-]{1,63}(?:(?:\.| \. | point | dot )[\p{L}\p{N}-]{1,63}){1,5}",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Email();

    // Un numéro peut être collé au mot qui l'annonce (« Tel699123456 »), jamais à une référence (« REF20261231 »).
    [GeneratedRegex(
        @"(?<![\d\w])(?:tel|telephone|téléphone|phone|whatsapp|mobile|contact|appel|call|sms|momo)?\+?\(?\d(?:[ .,_*|~\-()/·‐-―−]{0,3}\d){7,14}(?![\d\w])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Phone();

    [GeneratedRegex(@"^(\d{4}-\d{2}-\d{2}|\d{1,2} ?[/.\-] ?\d{1,2} ?[/.\-] ?\d{4}$|(19|20)\d{2} ?[/\-–] ?(19|20)\d{2}$)", RegexOptions.None,
        matchTimeoutMilliseconds: 2000)]
    private static partial Regex Day();

    [GeneratedRegex(@"(\b(f ?cfa|cfa|xaf|xof|cad|usd|eur|per year|par an)\b|[$€]|/h\b)", RegexOptions.NonBacktracking,
        matchTimeoutMilliseconds: 2000)]
    private static partial Regex Currency();

    [GeneratedRegex(@"\d ?(f ?cfa|cfa|xaf|xof|cad|usd|eur|[$€])\W*$", RegexOptions.NonBacktracking, matchTimeoutMilliseconds: 2000)]
    private static partial Regex PreviousAmount();
}