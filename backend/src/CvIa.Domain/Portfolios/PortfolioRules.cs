using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Domain.Portfolios;

/// <summary>UC-118 R1 : les six modèles, ouverts à tous les métiers.</summary>
public static class PortfolioTemplates
{
    public const string Kiosque = "kiosque";
    public const string Mosaique = "mosaique";
    public const string Defile = "defile";
    public const string Sommaire = "sommaire";
    public const string Studio = "studio";
    public const string Fil = "fil";

    public static IReadOnlyList<string> All { get; } = [Kiosque, Mosaique, Defile, Sommaire, Studio, Fil];
}

/// <summary>UC-118 R2 : les couleurs, dont les valeurs vivent dans le front.</summary>
public static class PortfolioPalettes
{
    public static IReadOnlyList<string> All { get; } = ["soleil", "lagune", "hibiscus", "craie", "nuit", "foret"];
}

/// <summary>UC-109 R3 : les rubriques qui se cachent.</summary>
public static class PortfolioSections
{
    public const string About = "about";
    public const string Path = "path";
    public const string Skills = "skills";
    public const string Links = "links";

    public static IReadOnlyList<string> All { get; } = [About, Path, Skills, Links];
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
    public const int MaxHeadline = 100;
    public const int MaxYear = 20;
    public const int MaxPlace = 80;
    public const int MaxLink = CvLinks.MaxLength;

    /// <summary>UC-102 R1.</summary>
    public const int DescriptionCredits = 1;

    private const int MinDescription = 60;

    /// <summary>Un texte sans caractère de contrôle, plus court que la borne ; sinon <see cref="PortfolioProjectInvalid"/>.</summary>
    public static string Text(string? text, int max)
    {
        var clean = string.Concat((text ?? "").ReplaceLineEndings("\n").Where(c => c == '\n' || !char.IsControl(c))).Trim();
        return clean.Length > max ? throw new PortfolioProjectInvalid() : clean;
    }

    /// <summary>Comme <see cref="Text"/>, sur une seule ligne.</summary>
    public static string Line(string? text, int max) => Text((text ?? "").ReplaceLineEndings(" "), max);

    /// <summary>R4 : la règle d'adresse est celle des liens du CV (<see cref="CvLinks.TryRead"/>).</summary>
    public static string Link(string? link) => CvLinks.TryRead(link, out var address) ? address : throw new PortfolioLinkInvalid();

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