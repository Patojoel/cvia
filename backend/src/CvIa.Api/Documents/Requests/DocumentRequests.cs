using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Documents.Requests;

/// <summary>UC-041, UC-045 : le modèle, le format et l'affichage de la photo à mémoriser.</summary>
public sealed record SaveCvLayoutRequest
{
    /// <summary>classic, modern, compact ou elegant ; il doit être proposé dans le pays du compte.</summary>
    [Required]
    [MaxLength(20)]
    public required string Template { get; init; }

    /// <summary>africa_fr, africa_en, france, canada, usa ou europass.</summary>
    [Required]
    [MaxLength(20)]
    public required string Format { get; init; }

    /// <summary>Montrer la photo ; ignoré par les formats où l'usage l'interdit (Canada, États-Unis).</summary>
    public required bool ShowPhoto { get; init; }
}

/// <summary>UC-048 : l'apparence du CV à mémoriser. Une couleur absente est celle du modèle.</summary>
public sealed record SaveCvStyleRequest
{
    /// <summary>lato, inter, merriweather ou source-sans.</summary>
    [Required]
    [MaxLength(20)]
    public required string Font { get; init; }

    /// <summary>small, normal ou large.</summary>
    [Required]
    [MaxLength(10)]
    public required string TextSize { get; init; }

    /// <summary>tight, normal ou airy.</summary>
    [Required]
    [MaxLength(10)]
    public required string Spacing { get; init; }

    /// <summary>square ou round.</summary>
    [Required]
    [MaxLength(10)]
    public required string PhotoShape { get; init; }

    /// <summary>Couleur principale (titres, filets, bandeau) en #RRGGBB, ou absente.</summary>
    [RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string? Accent { get; init; }

    /// <summary>Couleur du texte en #RRGGBB, ou absente.</summary>
    [RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string? TextColor { get; init; }

    /// <summary>Couleur du fond de la page en #RRGGBB, ou absente.</summary>
    [RegularExpression("^#[0-9A-Fa-f]{6}$")]
    public string? Background { get; init; }
}

/// <summary>UC-041 à UC-043 : la mise en page demandée. Modèle ou format inconnu : 422.</summary>
/// <param name="Template">classic, modern, compact ou elegant.</param>
/// <param name="Format">africa_fr, africa_en, france, canada, usa ou europass.</param>
/// <param name="ShowPhoto">Montrer la photo, si le format le permet.</param>
/// <param name="Language">Langue des titres des sections : fr ou en.</param>
public sealed record CvDocumentRequest(
    [property: Required, MaxLength(20)] string Template,
    [property: Required, MaxLength(20)] string Format,
    bool ShowPhoto,
    [property: Required, RegularExpression("^(fr|en)$")] string Language);