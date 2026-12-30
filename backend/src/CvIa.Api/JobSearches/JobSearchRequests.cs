using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.JobSearches;

/// <summary>UC-096, UC-112 : chercher des offres. L'id vient du front (UUID v7).</summary>
public sealed record RequestJobSearchRequest
{
    [Required]
    public required Guid Id { get; init; }

    /// <summary>Le métier à chercher, choisi dans le CV ou écrit par le candidat.</summary>
    [Required]
    [MaxLength(100)]
    public required string Job { get; init; }

    /// <summary>Le pays où chercher (ex. CM), ou vide pour partout dans le monde, à distance seulement.</summary>
    [Required(AllowEmptyStrings = true)]
    [RegularExpression("^([A-Z]{2})?$")]
    public required string CountryCode { get; init; }

    /// <summary>La ville, ou vide pour tout le pays.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(80)]
    public required string Town { get; init; }

    /// <summary>Combien d'offres : une quantité de <c>prices</c> (GET /me/job-searches/options). On ne paie que celles qui sont trouvées.</summary>
    [Required]
    public required int Offers { get; init; }

    /// <summary>Vrai pour ne chercher que des offres à distance.</summary>
    public bool IsRemote { get; init; }

    /// <summary>Le premier jour de parution voulu, 60 jours en arrière au plus. Sans <c>from</c> ni <c>to</c> : les 30 derniers jours.</summary>
    public DateOnly? From { get; init; }

    /// <summary>Le dernier jour de parution voulu, compris.</summary>
    public DateOnly? To { get; init; }

    /// <summary>fr ou en : la langue de la recherche et des raisons.</summary>
    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string Language { get; init; }

    /// <summary>Le CV adapté de départ, ou <c>null</c> pour le CV global.</summary>
    public Guid? TailoredCvId { get; init; }
}