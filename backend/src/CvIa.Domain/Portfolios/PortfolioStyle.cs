using CvIa.Domain.Portfolios.Errors;

namespace CvIa.Domain.Portfolios;

/// <summary>UC-109 R3, UC-118 R2 : la couleur et les rubriques cachées.</summary>
public sealed record PortfolioStyle(string Palette, IReadOnlyList<string> HiddenSections)
{
    /// <summary>Celui que le modèle a tant que le candidat n'a rien choisi.</summary>
    public static PortfolioStyle StartOf(string template) => template switch
    {
        PortfolioTemplates.Kiosque => new("soleil", []),
        PortfolioTemplates.Defile => new("hibiscus", []),
        PortfolioTemplates.Sommaire => new("craie", []),
        PortfolioTemplates.Studio => new("nuit", []),
        PortfolioTemplates.Fil => new("foret", []),
        _ => new("lagune", []),
    };

    /// <summary>Des choix connus ; chaque rubrique cachée une fois, dans l'ordre de <see cref="PortfolioSections.All"/>.</summary>
    public static PortfolioStyle Of(string palette, IReadOnlyList<string> hiddenSections)
    {
        ArgumentNullException.ThrowIfNull(hiddenSections);
        if (!PortfolioPalettes.All.Contains(palette))
        {
            throw new PortfolioPaletteUnknown();
        }

        if (hiddenSections.Any(section => !PortfolioSections.All.Contains(section)))
        {
            throw new PortfolioSectionUnknown();
        }

        return new PortfolioStyle(palette, [.. PortfolioSections.All.Where(hiddenSections.Contains)]);
    }
}

/// <summary>Tout ce que le candidat choisit pour l'allure et les textes de son site.</summary>
public sealed record PortfolioAppearance(
    string Template, string Palette, IReadOnlyList<string> HiddenSections, string Headline, string Intro);