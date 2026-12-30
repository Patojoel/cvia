using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Sharing;

/// <summary>UC-100 : la page à rendre publique. Sans <see cref="TailoredCvId"/> : le CV global.</summary>
public sealed record SavePublicLinkRequest
{
    [Required]
    [RegularExpression("^cv$")]
    public required string Kind { get; init; }

    public Guid? TailoredCvId { get; init; }

    /// <summary>Montrer le numéro de téléphone aux visiteurs.</summary>
    [Required]
    public required bool ShowsPhone { get; init; }
}