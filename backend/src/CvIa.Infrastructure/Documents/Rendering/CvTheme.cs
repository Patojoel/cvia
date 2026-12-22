using System.Globalization;

using CvIa.Domain.Documents;

namespace CvIa.Infrastructure.Documents.Rendering;

/// <summary>
/// Le style d'un modèle (UC-041), corrigé par l'apparence choisie (UC-048) : couleurs, police, taille du texte, espacement, forme de
/// la photo. Les couleurs sont en <c>#RRGGBB</c>.
/// </summary>
internal sealed record CvTheme(
    string Accent,
    string Text,
    string Muted,
    string Background,
    string OnAccent,
    string Font,
    float BodySize,
    float Spacing,
    bool Sidebar,
    bool Centered,
    bool RoundPhoto)
{
    private const string White = "#FFFFFF";

    /// <summary>Le style d'un modèle seul, sans apparence choisie.</summary>
    public static CvTheme Of(string template) => Of(template, CvStyleSettings.Default);

    public static CvTheme Of(string template, CvStyleSettings style)
    {
        var (accent, bodySize, spacing, sidebar, centered) = template switch
        {
            CvTemplates.Modern => ("#0F4C5C", 10f, 10f, true, false),
            CvTemplates.Compact => ("#374151", 9f, 6f, false, false),
            CvTemplates.Elegant => ("#7C2D12", 10f, 11f, false, true),
            _ => ("#1F2937", 10f, 9f, false, false),
        };
        var background = style.Background ?? CvColors.DefaultBackground;
        var text = style.TextColor ?? CvColors.DefaultText;

        // Couleur du modèle illisible sur le fond choisi : les titres prennent la couleur du texte.
        var chosenAccent = style.Accent
            ?? (CvColors.Contrast(accent, background) >= CvColors.MinAccentContrast ? accent : text);

        return new CvTheme(
            chosenAccent,
            text,
            Mix(text, background, 0.3),
            background,
            OnAccent: CvColors.Contrast(White, chosenAccent) >= CvColors.MinTextContrast ? White : "#111827",
            Font: style.Font,
            BodySize: bodySize + style.TextSize switch { CvTextSizes.Small => -1, CvTextSizes.Large => 1, _ => 0 },
            Spacing: spacing * style.Spacing switch { CvSpacings.Tight => 0.7f, CvSpacings.Airy => 1.35f, _ => 1f },
            sidebar,
            centered,
            RoundPhoto: style.PhotoShape == CvPhotoShapes.Round);
    }

    /// <summary>La couleur <paramref name="from"/> rapprochée de <paramref name="to"/> d'une part <paramref name="share"/> (0 à 1).</summary>
    private static string Mix(string from, string to, double share)
    {
        int Channel(string color, int start) => int.Parse(color.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        string Blend(int start) =>
            ((int)Math.Round(Channel(from, start) + ((Channel(to, start) - Channel(from, start)) * share))).ToString("X2", CultureInfo.InvariantCulture);
        return $"#{Blend(1)}{Blend(3)}{Blend(5)}";
    }
}