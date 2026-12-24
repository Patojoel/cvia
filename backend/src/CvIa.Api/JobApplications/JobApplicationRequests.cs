using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.JobApplications;

/// <summary>UC-090 : postuler. Les ids viennent du front (UUID v7) ; sans <see cref="TailoredCvId"/>, le CV global part.</summary>
public sealed record SendApplicationRequest
{
    [Required]
    public required Guid Id { get; init; }

    [Required]
    public required Guid SendId { get; init; }

    [Required]
    public required Guid OfferId { get; init; }

    public Guid? TailoredCvId { get; init; }

    /// <summary>email (envoyé par CV IA), whatsapp ou site (déjà envoyé par le candidat).</summary>
    [Required]
    [RegularExpression("^(email|whatsapp|site)$")]
    public required string Channel { get; init; }

    /// <summary>L'adresse, le numéro international ou la page de l'employeur ; vide permis pour whatsapp et site.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(2048)]
    public required string Recipient { get; init; }

    /// <summary>L'objet de l'e-mail ; ignoré ailleurs.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(300)]
    public required string Subject { get; init; }

    [Required]
    [MaxLength(6000)]
    public required string Body { get; init; }

    /// <summary>Joindre la lettre du CV adapté (e-mail seulement).</summary>
    public bool WithLetter { get; init; }
}

/// <summary>UC-092 : relancer. Mêmes champs que le premier envoi, sans l'offre ni le CV.</summary>
public sealed record SendFollowUpRequest
{
    [Required]
    public required Guid SendId { get; init; }

    [Required]
    [RegularExpression("^(email|whatsapp|site)$")]
    public required string Channel { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(2048)]
    public required string Recipient { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(300)]
    public required string Subject { get; init; }

    [Required]
    [MaxLength(6000)]
    public required string Body { get; init; }
}

/// <summary>UC-091 : l'étape notée. <see cref="OccursAt"/> : la date de l'entretien, seulement pour <c>interview</c>.</summary>
public sealed record RecordApplicationStepRequest
{
    [Required]
    public required Guid Id { get; init; }

    [Required]
    [RegularExpression("^(waiting|interview|refused|accepted)$")]
    public required string Step { get; init; }

    public DateTimeOffset? OccursAt { get; init; }
}

public sealed record WriteApplicationNoteRequest
{
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(3000)]
    public required string Note { get; init; }
}