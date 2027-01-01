using System.Text;
using System.Text.RegularExpressions;

using AngleSharp.Dom;

using CvIa.Domain.JobCatalog;

namespace CvIa.Infrastructure.JobCatalog.Reading;

/// <summary><c>Beyond</c> : ce qui suit la coupe. <c>Hidden</c> : ce que l'on tient pour caché, jugé mais jamais gardé.</summary>
internal sealed record PageText(string Visible, string Beyond, string Hidden);

/// <summary>
/// UC-120 R7 : le texte qu'une personne verrait. Scripts, styles, commentaires, éléments cachés (<c>hidden</c>, <c>display:none</c>,
/// <c>visibility:hidden</c>, taille 0) et caractères invisibles sont ôtés. Sans récursion : une page très imbriquée ne déborde pas.
/// </summary>
internal static partial class VisibleText
{
    // Un style plus long ne se lit pas : il est écrit pour nous ralentir.
    private const int MaxStyle = 4_096;

    private static readonly HashSet<string> Unread =
        new(StringComparer.OrdinalIgnoreCase) { "script", "style", "template", "head", "iframe" };

    private static readonly HashSet<string> Unseen = new(StringComparer.OrdinalIgnoreCase) { "noscript", "svg", "object" };

    private static readonly HashSet<string> Blocks = new(StringComparer.OrdinalIgnoreCase)
    {
        "address", "article", "aside", "br", "dd", "div", "dl", "dt", "footer", "h1", "h2", "h3", "h4", "h5", "h6", "header", "hr", "li",
        "main", "nav", "ol", "p", "section", "table", "td", "th", "tr", "ul",
    };

    public static PageText Of(INode root, int maxLength, CancellationToken cancellationToken)
    {
        var (seen, hidden) = (new StringBuilder(), new StringBuilder());
        var waiting = new Stack<(INode? Node, bool IsHidden)>();
        waiting.Push((root, false));
        while (waiting.TryPop(out var next))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var text = next.IsHidden ? hidden : seen;
            if (next.Node is null)
            {
                EndLine(text);
            }
            else if (next.Node is IText written)
            {
                Append(text, written.Data);
            }
            else if (next.Node is IElement element && !Unread.Contains(element.LocalName))
            {
                var isHidden = next.IsHidden || IsHidden(element);
                if (Blocks.Contains(element.LocalName))
                {
                    EndLine(text);
                    waiting.Push((null, next.IsHidden));
                }

                for (var i = element.ChildNodes.Length - 1; i >= 0; i--)
                {
                    waiting.Push((element.ChildNodes[i], isHidden));
                }
            }
        }

        var visible = Lines(seen);
        var cut = visible.Length <= maxLength ? visible.Length
            : char.IsHighSurrogate(visible[maxLength - 1]) ? maxLength - 1
            : maxLength;
        return new PageText(visible[..cut], visible[cut..], Lines(hidden));
    }

    private static string Lines(StringBuilder text) =>
        string.Join('\n', text.ToString().Split('\n').Select(line => Spaces().Replace(line, " ").Trim()).Where(line => line.Length > 0));

    // Des blocs imbriqués sans texte ne comptent pas dans la borne.
    private static void EndLine(StringBuilder text)
    {
        if (text.Length > 0 && text[^1] != '\n')
        {
            text.Append('\n');
        }
    }

    private static void Append(StringBuilder text, string written)
    {
        foreach (var rune in written.EnumerateRunes())
        {
            if (Rune.IsWhiteSpace(rune))
            {
                text.Append(' ');
            }
            else if (rune != Rune.ReplacementChar && !SourceText.IsHidden(rune))
            {
                text.Append(rune.ToString());
            }
        }
    }

    private static bool IsHidden(IElement element)
    {
        if (Unseen.Contains(element.LocalName) || element.HasAttribute("hidden"))
        {
            return true;
        }

        var style = element.GetAttribute("style");
        return style?.Length > MaxStyle
            || (style is not null && Hiding().IsMatch(Comment().Replace(style, "").Replace(" ", "", StringComparison.Ordinal)));
    }

    [GeneratedRegex(
        @"display:none|visibility:(hidden|collapse)|font-size:0(\.0+)?(?![.\d])|opacity:0(\.0+)?(?![.\d])",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Hiding();

    [GeneratedRegex(@"/\*.*?\*/|[\t\r\n]", RegexOptions.Singleline, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Comment();

    [GeneratedRegex(@"[ \t\r\f\v\u00A0]+", RegexOptions.None, matchTimeoutMilliseconds: 2000)]
    private static partial Regex Spaces();
}