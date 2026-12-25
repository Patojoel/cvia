using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.JobSearches;

/// <summary>UC-096 : chercher des offres pour 2 crédits. L'id vient du front (UUID v7).</summary>
public sealed record RequestJobSearchRequest
{
    [Required]
    public required Guid Id { get; init; }

    /// <summary>Le métier à chercher, choisi dans le CV ou écrit par le candidat.</summary>
    [Required]
    [MaxLength(100)]
    public required string Job { get; init; }

    /// <summary>La ville, ou vide pour tout le pays du compte.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(80)]
    public required string Town { get; init; }

    /// <summary>fr ou en : la langue de la recherche et des raisons.</summary>
    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string Language { get; init; }

    /// <summary>Le CV adapté de départ, ou <c>null</c> pour le CV global.</summary>
    public Guid? TailoredCvId { get; init; }
}