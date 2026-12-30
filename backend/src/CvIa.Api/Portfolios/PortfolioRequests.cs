using System.ComponentModel.DataAnnotations;

using CvIa.Domain.Portfolios;

namespace CvIa.Api.Portfolios;

/// <summary>
/// UC-109, UC-118 : le modèle (kiosque, mosaique, defile, sommaire, studio, fil), la couleur (soleil, lagune, hibiscus, craie, nuit, foret),
/// les rubriques cachées (about, path, skills, links), la phrase d'accueil et la présentation, vides permises.
/// </summary>
public sealed record SavePortfolioRequest
{
    [Required]
    [MaxLength(20)]
    public required string Template { get; init; }

    [Required]
    [MaxLength(20)]
    public required string Palette { get; init; }

    [Required]
    [MaxLength(10)]
    public required IReadOnlyList<string> HiddenSections { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(PortfolioRules.MaxHeadline)]
    public required string Headline { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(PortfolioRules.MaxIntro)]
    public required string Intro { get; init; }
}

/// <summary>UC-101, UC-109 : un projet. Seul le titre est obligatoire.</summary>
public sealed record SavePortfolioProjectRequest
{
    [Required]
    [MaxLength(PortfolioRules.MaxTitle)]
    public required string Title { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(PortfolioRules.MaxTitle)]
    public required string Role { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(PortfolioRules.MaxYear)]
    public required string Year { get; init; }

    /// <summary>Le lieu ou le client.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(PortfolioRules.MaxPlace)]
    public required string Place { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(PortfolioRules.MaxDescription)]
    public required string Description { get; init; }

    [Required]
    [MaxLength(PortfolioRules.MaxLinks)]
    public required IReadOnlyList<string> Links { get; init; }
}

/// <summary>
/// UC-110 : l'adresse déjà convertie (3 à 40 lettres sans accent, chiffres ou tirets), le téléphone montré ou non, le site proposé ou non
/// aux moteurs de recherche.
/// </summary>
public sealed record PublishSiteRequest
{
    // Large : une adresse de plus de 40 caractères doit répondre 422 PORTFOLIO_ADDRESS_INVALID, règle tenue par le domaine.
    [Required]
    [MaxLength(100)]
    public required string Address { get; init; }

    [Required]
    public required bool ShowsPhone { get; init; }

    [Required]
    public required bool IsListed { get; init; }
}

/// <summary>UC-102 : ce que le candidat dit du projet. <see cref="Id"/> : généré par le front (UUID v7).</summary>
public sealed record RequestProjectDescriptionRequest
{
    [Required]
    public required Guid Id { get; init; }

    [Required]
    [MaxLength(PortfolioRules.MaxTitle)]
    public required string Title { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(PortfolioRules.MaxTitle)]
    public required string Role { get; init; }

    [Required]
    [StringLength(1500, MinimumLength = 30)]
    public required string Notes { get; init; }

    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string Language { get; init; }
}