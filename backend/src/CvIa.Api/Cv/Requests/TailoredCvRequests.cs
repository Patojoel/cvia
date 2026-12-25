using System.ComponentModel.DataAnnotations;

using CvIa.Domain.Cv;

namespace CvIa.Api.Cv.Requests;

/// <summary>UC-060 : l'offre prête et la langue du CV adapté (fr ou en, par défaut celle de l'offre). L'id vient du front (UUID v7).</summary>
public sealed record RequestTailoredCvRequest
{
    [Required]
    public required Guid Id { get; init; }

    [Required]
    public required Guid OfferId { get; init; }

    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string Language { get; init; }

    /// <summary>UC-062 R2 : avec un ton (formal, administrative ou modern), la lettre est écrite avec le CV, 4 crédits en tout.</summary>
    [RegularExpression("^(formal|administrative|modern)$")]
    public string? LetterTone { get; init; }
}

/// <summary>
/// UC-097 : traduire un CV adapté (<see cref="TailoredCvId"/>) ou, sans lui, le CV global. <see cref="Id"/> : celui de la traduction, généré
/// par le front (UUID v7).
/// </summary>
public sealed record RequestCvTranslationRequest
{
    [Required]
    public required Guid Id { get; init; }

    public Guid? TailoredCvId { get; init; }

    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string Language { get; init; }
}

/// <summary>UC-061 : le nouveau titre (1 à 60 caractères) et la <c>version</c> lue.</summary>
public sealed record RenameTailoredCvRequest
{
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }

    [Required]
    [MaxLength(60)]
    public required string Title { get; init; }
}

/// <summary>UC-061 : l'id de la copie, généré par le front.</summary>
public sealed record DuplicateTailoredCvRequest
{
    [Required]
    public required Guid Id { get; init; }
}
/// <summary>UC-063 : le CV adapté à créer (id du front), l'offre prête et la langue ; les réponses viennent du brouillon enregistré.</summary>
public sealed record RequestTailoredCvFromDraftRequest
{
    [Required]
    public required Guid Id { get; init; }

    [Required]
    public required Guid OfferId { get; init; }

    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string Language { get; init; }
}

/// <summary>UC-064 : le contenu complet du CV adapté et la <c>version</c> lue.</summary>
public sealed record EditTailoredCvRequest
{
    [Required]
    public required CvDocument Document { get; init; }

    [Range(0, int.MaxValue)]
    public required int Version { get; init; }
}

/// <summary>UC-067 : les CV adaptés à mettre à jour depuis le CV global (1 à 50).</summary>
public sealed record UpdateTailoredCvsRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(50)]
    public required IReadOnlyList<Guid> Ids { get; init; }
}

/// <summary>UC-062 : le ton de la lettre (formal, administrative ou modern) ; une nouvelle demande remplace la lettre (2 crédits).</summary>
public sealed record RequestCoverLetterRequest
{
    [Required]
    [RegularExpression("^(formal|administrative|modern)$")]
    public required string Tone { get; init; }
}

/// <summary>UC-062 R7 : le texte modifié à la main (5 000 caractères au plus) et la <c>version</c> lue.</summary>
public sealed record EditCoverLetterRequest
{
    [Required]
    [MaxLength(5000)]
    public required string Body { get; init; }

    [Range(0, int.MaxValue)]
    public required int Version { get; init; }
}

/// <summary>UC-068 : la langue des questions (fr ou en).</summary>
public sealed record RequestOfferComparisonRequest
{
    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string Language { get; init; }
}

/// <summary>UC-068 : les réponses aux questions de l'offre (1 à 8).</summary>
public sealed record AnswerOfferQuestionsRequest
{
    [Required]
    [MinLength(1)]
    [MaxLength(8)]
    public required IReadOnlyList<OfferAnswerRequest> Answers { get; init; }
}

/// <summary>
/// Une réponse : la demande, le niveau (often, some ou never), l'entreprise du poste (vide : ailleurs) et la phrase lue avant de confirmer
/// (vide pour never).
/// </summary>
public sealed record OfferAnswerRequest
{
    [Required]
    [MaxLength(60)]
    public required string Demand { get; init; }

    [Required]
    [RegularExpression("^(often|some|never)$")]
    public required string Level { get; init; }

    [MaxLength(120)]
    public string? Place { get; init; }

    [MaxLength(120)]
    public string? Statement { get; init; }
}