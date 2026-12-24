using System.Net;
using System.Text;
using System.Text.RegularExpressions;

using UglyToad.PdfPig;

namespace CvIa.Infrastructure.JobOffers.Reading;

/// <summary>UC-052 : le texte lisible d'une page HTML (sans scripts, styles ni balises) ou d'un PDF.</summary>
internal static partial class PageText
{
    public static string FromHtml(string html)
    {
        var withoutCode = HiddenBlocks().Replace(Comments().Replace(html, " "), " ");
        var withBreaks = BlockTags().Replace(withoutCode, "\n");
        var text = WebUtility.HtmlDecode(AnyTag().Replace(withBreaks, " "));
        var lines = text.Split('\n')
            .Select(line => Spaces().Replace(line, " ").Trim())
            .Where(line => line.Length > 0);
        return string.Join('\n', lines);
    }

    public static string FromPdf(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        var text = new StringBuilder();
        foreach (var page in document.GetPages())
        {
            text.AppendLine(page.Text);
        }

        return text.ToString().Trim();
    }

    [GeneratedRegex(@"<!--[\s\S]*?-->", RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Comments();

    [GeneratedRegex(@"<(script|style|noscript|svg|template|head)\b[\s\S]*?</\1\s*>", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 2000)]
    private static partial Regex HiddenBlocks();

    [GeneratedRegex(@"<(br|/p|/div|/li|/h[1-6]|/tr|/section|/article)\b[^>]*>", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 2000)]
    private static partial Regex BlockTags();

    [GeneratedRegex(@"<[^>]+>", RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    private static partial Regex AnyTag();

    [GeneratedRegex(@"[ \t\r\f\v\u00A0]+", RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Spaces();
}