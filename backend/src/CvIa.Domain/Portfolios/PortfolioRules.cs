using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Domain.Portfolios;

/// <summary>UC-101 R2 : un modèle par famille de métiers ; il règle l'ordre et l'allure de la page.</summary>
public static class PortfolioTemplates
{
    public const string General = "general";

    public static IReadOnlyList<string> All { get; } = ["developer", "designer", "communication", "architecture", "photo_video", General];
}

/// <summary>UC-101 et UC-102 : bornes d'un portfolio et contrôle anti-invention d'une description écrite par l'assistant.</summary>
public static class PortfolioRules
{
    public const int MaxProjects = 12;
    public const int MaxImages = 5;
    public const int MaxLinks = 3;
    public const int MaxIntro = 600;
    public const int MaxTitle = 100;
    public const int MaxDescription = 1_200;
    public const int MaxLink = 300;

    /// <summary>UC-102 R1.</summary>
    public const int DescriptionCredits = 1;

    private const int MinDescription = 60;

    /// <summary>Un texte sans caractère de contrôle, plus court que la borne ; sinon <see cref="PortfolioProjectInvalid"/>.</summary>
    public static string Text(string? text, int max)
    {
        var clean = string.Concat((text ?? "").ReplaceLineEndings("\n").Where(c => c == '\n' || !char.IsControl(c))).Trim();
        return clean.Length > max ? throw new PortfolioProjectInvalid() : clean;
    }

    /// <summary>R4 : une adresse https d'un vrai site, sans identifiants ; jamais javascript:, une adresse IP ou localhost.</summary>
    public static string Link(string? link)
    {
        var text = (link ?? "").Trim();
        if (text.Length is 0 or > MaxLink
            || !Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || uri.UserInfo.Length > 0
            || uri.HostNameType != UriHostNameType.Dns
            || !uri.Host.Contains('.', StringComparison.Ordinal))
        {
            throw new PortfolioLinkInvalid();
        }

        return uri.AbsoluteUri.Length > MaxLink ? throw new PortfolioLinkInvalid() : uri.AbsoluteUri;
    }

    /// <summary>
    /// UC-102 R2 : la description ne cite que ce que le candidat a dit. Un nombre ou un nom (outil, client, lieu) absent de sa réponse, un lien
    /// ou une longueur hors bornes : sortie refusée.
    /// </summary>
    public static string CheckDescription(string answers, string written)
    {
        ArgumentNullException.ThrowIfNull(written);
        var text = written.ReplaceLineEndings("\n").Trim();
        return text.Length is < MinDescription or > MaxDescription
            || text.Any(c => c != '\n' && char.IsControl(c))
            || CvFacts.AddsNumbers(answers, text)
            || CoverLetterRules.AddsNames(answers, text)
            || WrittenTexts.AddsDiploma(answers, text)
            || WrittenTexts.AddsDuration(answers, text)
            || WrittenTexts.AddsSpelledNumber(answers, text)
            || TailoringGuard.UnknownTools(TailoringGuard.WordsOf(answers), text).Any()
            || WrittenTexts.HasContact(text)
                ? throw new AiOutputRejected()
                : text;
    }
}