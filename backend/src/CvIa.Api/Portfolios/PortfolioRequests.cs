using System.ComponentModel.DataAnnotations;

using CvIa.Domain.Portfolios;

namespace CvIa.Api.Portfolios;

/// <summary>UC-101 : le modèle (developer, designer, communication, architecture, photo_video, general) et la présentation, vide permise.</summary>
public sealed record SavePortfolioRequest
{
    [Required]
    [MaxLength(20)]
    public required string Template { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(PortfolioRules.MaxIntro)]
    public required string Intro { get; init; }
}

/// <summary>UC-101 : un projet. Seul le titre est obligatoire.</summary>
public sealed record SavePortfolioProjectRequest
{
    [Required]
    [MaxLength(PortfolioRules.MaxTitle)]
    public required string Title { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(PortfolioRules.MaxTitle)]
    public required string Role { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(PortfolioRules.MaxDescription)]
    public required string Description { get; init; }

    [Required]
    [MaxLength(PortfolioRules.MaxLinks)]
    public required IReadOnlyList<string> Links { get; init; }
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