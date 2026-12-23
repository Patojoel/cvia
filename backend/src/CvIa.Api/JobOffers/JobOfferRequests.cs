using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.JobOffers;

/// <summary>UC-050 : une offre donnée par son texte (100 à 15 000 caractères). L'id vient du front (UUID v7).</summary>
public sealed record SubmitJobOfferTextRequest
{
    [Required]
    public required Guid Id { get; init; }

    /// <summary>Le texte de l'annonce, copié tel quel.</summary>
    [Required]
    [MaxLength(16_000)]
    public required string Text { get; init; }
}

/// <summary>UC-052 : une offre donnée par son lien (http ou https, page publique). L'id vient du front (UUID v7).</summary>
public sealed record SubmitJobOfferLinkRequest
{
    [Required]
    public required Guid Id { get; init; }

    /// <summary>L'adresse de l'annonce, telle que copiée.</summary>
    [Required]
    [MaxLength(2048)]
    public required string Url { get; init; }
}

/// <summary>UC-053 : la fiche corrigée par le candidat, avec la <c>version</c> lue.</summary>
public sealed record CorrectJobOfferSheetRequest
{
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }

    [Required]
    [MaxLength(200)]
    public required string Title { get; init; }

    [Required]
    [MaxLength(200)]
    public required string Company { get; init; }

    [Required]
    [MaxLength(200)]
    public required string Location { get; init; }

    /// <summary>cdi, cdd, internship, freelance, temporary, other, ou vide.</summary>
    [Required(AllowEmptyStrings = true)]
    [RegularExpression("^(|cdi|cdd|internship|freelance|temporary|other)$")]
    public required string ContractType { get; init; }

    [Required]
    [MaxLength(20)]
    public required IReadOnlyList<string> Missions { get; init; }

    [Required]
    [MaxLength(30)]
    public required IReadOnlyList<string> Skills { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(700)]
    public required string Education { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(700)]
    public required string Experience { get; init; }

    /// <summary>fr ou en : la langue du futur CV adapté par défaut.</summary>
    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string Language { get; init; }

    public DateOnly? Deadline { get; init; }
}