using System.Globalization;
using System.Text.RegularExpressions;

namespace CvIa.Domain.Cv;

/// <summary>
/// UC-108 : ce qui fait un lien sûr (la même règle que les liens d'un projet de portfolio, UC-101 R4), son écriture courte, et les adresses
/// écrites dans le texte d'un ancien CV.
/// </summary>
public static partial class CvLinks
{
    public const int Max = 8;
    public const int MaxLength = 300;

    /// <summary>Le début du texte d'un ancien CV où chercher des adresses.</summary>
    private const int MaxExamined = 50_000;

    /// <summary>Une adresse https d'un vrai site, sans identifiants ; jamais javascript:, une adresse IP ou localhost.</summary>
    public static bool TryRead(string? link, out string address)
    {
        address = "";
        var text = (link ?? "").Trim();
        if (text.Length is 0 or > MaxLength
            || text.Any(IsHidden)
            || !Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || uri.UserInfo.Length > 0
            || uri.HostNameType != UriHostNameType.Dns
            || !uri.Host.Contains('.', StringComparison.Ordinal)
            || uri.AbsoluteUri.Length > MaxLength)
        {
            return false;
        }

        address = uri.AbsoluteUri;
        return true;
    }

    /// <summary>Ce qui ne se voit pas : caractère nul (refusé par PostgreSQL), sens d'écriture inversé, espace sans largeur.</summary>
    private static bool IsHidden(char c) => char.IsControl(c) || char.GetUnicodeCategory(c) == UnicodeCategory.Format;

    /// <summary>Deux écritures d'une même adresse : « www. », la casse et le « / » final ne comptent pas.</summary>
    public static string Key(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return url;
        }

        var host = uri.Host.StartsWith("www.", StringComparison.Ordinal) ? uri.Host[4..] : uri.Host;
        return $"{host}{uri.AbsolutePath.TrimEnd('/').ToLowerInvariant()}{uri.Query}{uri.Fragment}";
    }

    /// <summary>R7 : sans « https:// », « www. » ni « / » final.</summary>
    public static string Shown(string url)
    {
        var text = url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? url[8..] : url;
        return (text.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? text[4..] : text).TrimEnd('/');
    }

    /// <summary>
    /// R8 : sans IA. Une adresse sans « https:// » n'est reprise que si elle ne peut pas être autre chose : « www. », un profil d'un site
    /// connu, une page hébergée (github.io…) ou ce qui suit « Portfolio : » ou « Site web : ». « Node.js » et « ASP.NET » ne sont pas des liens.
    /// </summary>
    public static IReadOnlyList<CvLink> FoundIn(string? text)
    {
        var examined = text is null ? "" : text.Length > MaxExamined ? text[..MaxExamined] : text;
        var found = new List<CvLink>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            foreach (Match match in Address().Matches(examined))
            {
                var written = match.Value.TrimEnd('.', ':', '!', '?', '-');
                var hasScheme = written.Contains("://", StringComparison.Ordinal);
                var before = examined[Math.Max(0, match.Index - 40)..match.Index];
                if (!TryRead(hasScheme ? written : "https://" + written, out var url)
                    || (!hasScheme && !IsSurelyALink(url, written, before))
                    || !seen.Add(Key(url)))
                {
                    continue;
                }

                found.Add(new CvLink(url));
                if (found.Count == Max)
                {
                    break;
                }
            }
        }
        catch (RegexMatchTimeoutException)
        {
            return [];
        }

        return found;
    }

    public static CvDocument OfImport(CvDocument read, string? fileText)
    {
        ArgumentNullException.ThrowIfNull(read);
        return read with { Links = FoundIn(fileText) };
    }

    private static bool IsSurelyALink(string url, string written, string before)
    {
        var uri = new Uri(url);
        var hasPath = uri.AbsolutePath.Length > 1;
        return written.StartsWith("www.", StringComparison.OrdinalIgnoreCase)
            || (hasPath && CvLinkSites.Of(url) != CvLinkSites.Website)
            || HostedPages.Any(suffix => uri.Host.EndsWith(suffix, StringComparison.Ordinal))
            || Label().IsMatch(before);
    }

    private static readonly string[] HostedPages = [".github.io", ".gitlab.io", ".vercel.app", ".netlify.app"];

    // Un mot entier qui n'est ni dans un e-mail (« @ » avant ou après) ni au milieu d'une autre adresse.
    [GeneratedRegex(
        @"(?<![\w@.+/:\-])(?:https?://)?(?:[a-z0-9\-]+\.)+[a-z]{2,24}(?![\w@+\-])(?:/[^\s<>()\[\]""|,;]*)?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Address();

    [GeneratedRegex(@"(?:portfolio|portefolio|site(?: web| internet)?|website|blog)[ \t]*:[ \t]*\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial Regex Label();
}