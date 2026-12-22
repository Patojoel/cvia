using System.Globalization;

using CvIa.Domain.Documents.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.Documents;

/// <summary>UC-048 R1 : les polices proposées, embarquées dans le PDF.</summary>
public static class CvFonts
{
    public const string Lato = "lato";
    public const string Inter = "inter";
    public const string Merriweather = "merriweather";
    public const string SourceSans = "source-sans";

    public static IReadOnlyList<string> All { get; } = [Lato, Inter, Merriweather, SourceSans];
}

/// <summary>UC-048 R1 : la taille du texte, relative à celle du modèle.</summary>
public static class CvTextSizes
{
    public const string Small = "small";
    public const string Normal = "normal";
    public const string Large = "large";

    public static IReadOnlyList<string> All { get; } = [Small, Normal, Large];
}

/// <summary>UC-048 R1 : l'espacement, relatif à celui du modèle.</summary>
public static class CvSpacings
{
    public const string Tight = "tight";
    public const string Normal = "normal";
    public const string Airy = "airy";

    public static IReadOnlyList<string> All { get; } = [Tight, Normal, Airy];
}

/// <summary>UC-048 R1 : la forme de la photo.</summary>
public static class CvPhotoShapes
{
    public const string Square = "square";
    public const string Round = "round";

    public static IReadOnlyList<string> All { get; } = [Square, Round];
}

/// <summary>
/// UC-048 R1 : les réglages d'apparence. Une couleur <c>null</c> est celle du modèle (R6) : changer de modèle garde les couleurs choisies,
/// et « Revenir aux réglages du modèle » remet <see cref="Default"/>.
/// </summary>
public sealed record CvStyleSettings(
    string Font, string TextSize, string Spacing, string PhotoShape, string? Accent, string? TextColor, string? Background)
{
    public static CvStyleSettings Default { get; } =
        new(CvFonts.Lato, CvTextSizes.Normal, CvSpacings.Normal, CvPhotoShapes.Square, null, null, null);
}

/// <summary>UC-048 R2, R3 : couleurs au format <c>#RRGGBB</c> et contraste WCAG.</summary>
public static class CvColors
{
    /// <summary>Texte et fond quand le candidat n'a rien choisi.</summary>
    public const string DefaultText = "#000000";
    public const string DefaultBackground = "#FFFFFF";

    /// <summary>R3 : WCAG AA pour le texte, 3:1 pour les titres et filets.</summary>
    public const double MinTextContrast = 4.5;
    public const double MinAccentContrast = 3.0;

    /// <summary>« #1f2937 » devient « #1F2937 » ; autre chose qu'un code à 6 chiffres hexadécimaux est refusé.</summary>
    public static string? Normalize(string? color)
    {
        if (color is null)
        {
            return null;
        }

        var ok = color.Length == 7 && color[0] == '#' && color.Skip(1).All(char.IsAsciiHexDigit);
        return ok ? color.ToUpperInvariant() : throw new CvStyleInvalid();
    }

    /// <summary>Le rapport de contraste WCAG 2 entre deux couleurs (de 1 à 21).</summary>
    public static double Contrast(string first, string second)
    {
        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(string color)
    {
        double Channel(int start)
        {
            var value = int.Parse(color.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(1)) + (0.7152 * Channel(3)) + (0.0722 * Channel(5));
    }
}

/// <summary>
/// UC-048 : l'apparence du CV choisie par un candidat, une seule par compte (R7). Son id est celui du compte. La changer est gratuit (R5).
/// </summary>
public sealed class CvStyle : AggregateRoot
{
    private CvStyle(Guid userId, CvStyleSettings settings, DateTimeOffset updatedAt)
        : base(userId)
    {
        Settings = settings;
        UpdatedAt = updatedAt;
    }

    private CvStyle(Guid userId, CvStyleSettings settings, DateTimeOffset updatedAt, int version)
        : base(userId, version)
    {
        Settings = settings;
        UpdatedAt = updatedAt;
    }

    public Guid UserId => Id;

    public CvStyleSettings Settings { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static CvStyle Choose(Guid userId, CvStyleSettings settings, DateTimeOffset now) => new(userId, Check(settings), now);

    public static CvStyle Restore(Guid userId, CvStyleSettings settings, DateTimeOffset updatedAt, int version) =>
        new(userId, settings, updatedAt, version);

    public void Change(CvStyleSettings settings, DateTimeOffset now)
    {
        Settings = Check(settings);
        UpdatedAt = now;
    }

    /// <summary>
    /// Une valeur inconnue ou une couleur mal écrite est refusée ; un texte illisible sur le fond (sous 4,5:1), ou une couleur
    /// principale sous 3:1, aussi (R3). Rend les réglages avec les couleurs écrites en majuscules.
    /// </summary>
    public static CvStyleSettings Check(CvStyleSettings settings)
    {
        if (!CvFonts.All.Contains(settings.Font) || !CvTextSizes.All.Contains(settings.TextSize)
            || !CvSpacings.All.Contains(settings.Spacing) || !CvPhotoShapes.All.Contains(settings.PhotoShape))
        {
            throw new CvStyleInvalid();
        }

        var normalized = settings with
        {
            Accent = CvColors.Normalize(settings.Accent),
            TextColor = CvColors.Normalize(settings.TextColor),
            Background = CvColors.Normalize(settings.Background),
        };
        var background = normalized.Background ?? CvColors.DefaultBackground;
        if (CvColors.Contrast(normalized.TextColor ?? CvColors.DefaultText, background) < CvColors.MinTextContrast
            || (normalized.Accent is { } accent && CvColors.Contrast(accent, background) < CvColors.MinAccentContrast))
        {
            throw new CvColorUnreadable();
        }

        return normalized;
    }
}