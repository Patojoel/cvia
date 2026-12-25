using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.JobApplications;

/// <summary>UC-090 : noter la candidature envoyée par le candidat. Les ids viennent du front (UUID v7) ; sans <see cref="TailoredCvId"/>, c'est le CV global.</summary>
public sealed record SendApplicationRequest
{
    [Required]
    public required Guid Id { get; init; }

    [Required]
    public required Guid SendId { get; init; }

    [Required]
    public required Guid OfferId { get; init; }

    public Guid? TailoredCvId { get; init; }

    /// <summary>L'application par laquelle le candidat a envoyé : email ou whatsapp.</summary>
    [Required]
    [RegularExpression("^(email|whatsapp)$")]
    public required string Channel { get; init; }

    /// <summary>L'adresse ou le numéro international de l'employeur ; vide permis pour whatsapp.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(254)]
    public required string Recipient { get; init; }

    /// <summary>L'objet de l'e-mail ; ignoré pour whatsapp.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(300)]
    public required string Subject { get; init; }

    [Required]
    [MaxLength(6000)]
    public required string Body { get; init; }
}

/// <summary>
/// UC-098 : le message à écrire. <see cref="Id"/> : généré par le front (UUID v7) ; sans <see cref="TailoredCvId"/>, à partir du CV global ;
/// <see cref="Tone"/> : formal, administrative ou modern.
/// </summary>
public sealed record RequestWrittenMessageRequest
{
    [Required]
    public required Guid Id { get; init; }

    public Guid? TailoredCvId { get; init; }

    [Required]
    [RegularExpression("^(email|whatsapp)$")]
    public required string Channel { get; init; }

    [Required]
    [RegularExpression("^(formal|administrative|modern)$")]
    public required string Tone { get; init; }
}

/// <summary>UC-092 : relancer. Mêmes champs que le premier envoi, sans l'offre ni le CV.</summary>
public sealed record SendFollowUpRequest
{
    [Required]
    public required Guid SendId { get; init; }

    [Required]
    [RegularExpression("^(email|whatsapp)$")]
    public required string Channel { get; init; }

    [Required(AllowEmptyStrings = true)]
    [MaxLength(254)]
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