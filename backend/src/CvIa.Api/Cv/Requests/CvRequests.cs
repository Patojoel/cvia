using System.ComponentModel.DataAnnotations;

using CvIa.Domain.Cv;

namespace CvIa.Api.Cv.Requests;

/// <summary>UC-031 : les réponses du parcours guidé et la question atteinte. Les bornes du document sont vérifiées par le domaine (422).</summary>
public sealed record SaveCvDraftRequest
{
    /// <summary>Les réponses, rangées dans les sections du CV.</summary>
    [Required]
    public required CvDocument Document { get; init; }

    /// <summary>La question atteinte (ex. identity.headline, finish).</summary>
    [Required]
    [RegularExpression("^[a-z]{1,20}(\\.[a-zA-Z]{1,20})?$")]
    public required string Step { get; init; }
}

/// <summary>UC-038 : le premier CV, écrit par le candidat. L'id vient du front (UUID v7).</summary>
public sealed record CreateGlobalCvRequest
{
    /// <summary>L'id du CV à créer ; le même envoi répété rend le même CV.</summary>
    [Required]
    [RegularExpression("^[0-9a-f]{8}-[0-9a-f]{4}-7[0-9a-f]{3}-[0-9a-f]{4}-[0-9a-f]{12}$")]
    public required Guid Id { get; init; }

    /// <summary>Le contenu complet du CV ; le nom est obligatoire.</summary>
    [Required]
    public required CvDocument Document { get; init; }
}

/// <summary>UC-036 : le CV global modifié à la main, avec la version lue.</summary>
public sealed record EditGlobalCvRequest
{
    /// <summary>Le contenu complet du CV.</summary>
    [Required]
    public required CvDocument Document { get; init; }

    /// <summary>La version lue par GET /me/cv (ou rendue par le dernier enregistrement).</summary>
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }
}

/// <summary>UC-034 R9 : le contenu de l'import, vérifié et corrigé par le candidat.</summary>
public sealed record ConfirmCvImportRequest
{
    /// <summary>Le contenu à enregistrer comme CV global.</summary>
    [Required]
    public required CvDocument Document { get; init; }
}

/// <summary>UC-093 : un métier touché ou écrit, et la langue du CV (fr ou en).</summary>
public sealed record SuggestJobChoicesRequest
{
    [Required]
    [MaxLength(120)]
    public required string Title { get; init; }

    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string Language { get; init; }
}

/// <summary>UC-032 : le texte à reformuler.</summary>
public sealed record RewriteTextRequest
{
    /// <summary>La réponse du candidat.</summary>
    [Required]
    [MinLength(3)]
    [MaxLength(2_000)]
    public required string Text { get; init; }

    /// <summary>summary (une ligne) ou missions (une mission par ligne).</summary>
    [Required]
    [RegularExpression("^(summary|missions)$")]
    public required string Kind { get; init; }

    /// <summary>Langue du texte : fr ou en.</summary>
    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string Language { get; init; }
}
/// <summary>UC-046 R7 : la photo à montrer sur le CV.</summary>
public sealed record ChooseCvPhotoRequest
{
    /// <summary>true : la photo retouchée ; false : l'originale.</summary>
    public required bool Retouched { get; init; }
}

/// <summary>UC-046 : la retouche demandée.</summary>
public sealed record RequestPhotoRetouchRequest
{
    /// <summary>Ajouter une tenue professionnelle (veste et chemise).</summary>
    public required bool Attire { get; init; }
}
/// <summary>UC-047 : les sections à faire améliorer par l'IA (1 crédit pour une section, 2 pour plusieurs).</summary>
public sealed record RequestCvImprovementRequest
{
    /// <summary>headline, summary, skills, projects, volunteering ou interests (expériences et formations exclues).</summary>
    [Required]
    [MinLength(1)]
    [MaxLength(6)]
    public required IReadOnlyList<string> Sections { get; init; }

    /// <summary>none, shorter (plus court), formal (plus formel) ou impactful (plus percutant).</summary>
    [Required]
    [RegularExpression("^(none|shorter|formal|impactful)$")]
    public required string Tone { get; init; }

    /// <summary>Consigne facultative du candidat (200 caractères au plus) ; une préférence de style, jamais un fait à ajouter.</summary>
    [MaxLength(200)]
    public string Instruction { get; init; } = "";

    /// <summary>Langue du CV : fr ou en.</summary>
    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string Language { get; init; }

    /// <summary>UC-064 R2 : un CV adapté prêt à améliorer à la place du CV global (1 crédit, quelle que soit la portée).</summary>
    public Guid? TailoredCvId { get; init; }
}