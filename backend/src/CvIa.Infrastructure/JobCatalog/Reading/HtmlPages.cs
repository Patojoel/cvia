using System.Diagnostics;
using System.Text;

using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using AngleSharp.Html.Parser.Tokens;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary>
/// Une page venue d'un site. Certaines balises font recopier au lecteur toutes celles restées ouvertes : quelques centaines de kilo-octets
/// prennent alors des gigaoctets. La lecture s'arrête au-delà de 200 balises de mise en forme ouvertes, et au-delà d'un budget de mémoire
/// et de temps, qu'aucune vraie page n'atteint.
/// </summary>
internal static class HtmlPages
{
    private const int MaxOpenFormatting = 200;
    private const long MaxAllocatedBytes = 256L * 1024 * 1024;
    private static readonly TimeSpan MaxDuration = TimeSpan.FromSeconds(10);

    private static readonly string[] Formatting =
        ["a", "b", "big", "code", "em", "font", "i", "nobr", "s", "small", "strike", "strong", "tt", "u"];

    /// <returns><c>null</c> : page refusée, illisible.</returns>
    public static IHtmlDocument? TryParse(byte[] content, string? charset, CancellationToken cancellationToken)
    {
        var open = new int[Formatting.Length];
        var total = 0;
        // La lecture se fait sur ce seul fil : ce qu'il alloue est ce que la page coûte.
        var before = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();
        var parser = new HtmlParser(new HtmlParserOptions
        {
            OnToken = (token, _) =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (token.Type is HtmlTokenType.StartTag or HtmlTokenType.EndTag
                    && Array.IndexOf(Formatting, token.Name.ToString()) is >= 0 and var tag)
                {
                    if (token.Type == HtmlTokenType.StartTag)
                    {
                        open[tag]++;
                        total++;
                    }
                    else if (open[tag] > 0)
                    {
                        open[tag]--;
                        total--;
                    }
                }

                if (total > MaxOpenFormatting
                    || GC.GetAllocatedBytesForCurrentThread() - before > MaxAllocatedBytes
                    || Stopwatch.GetElapsedTime(started) > MaxDuration)
                {
                    throw new PageRefused();
                }
            },
        });
        try
        {
            try
            {
                if (charset is not null)
                {
                    return parser.ParseDocument(Encoding.GetEncoding(charset.Trim('"')).GetString(content));
                }
            }
            catch (ArgumentException)
            {
                // Un jeu de caractères inconnu : celui que la page annonce, sinon UTF-8.
            }

            return parser.ParseDocument(new MemoryStream(content));
        }
        catch (PageRefused)
        {
            return null;
        }
    }

    private sealed class PageRefused : Exception;
}