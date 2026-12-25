using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Sharing;

/// <summary>UC-100 : la page à rendre publique. Sans <see cref="TailoredCvId"/> : le CV global, ou le portfolio.</summary>
public sealed record SavePublicLinkRequest : IValidatableObject
{
    [Required]
    [RegularExpression("^(cv|portfolio)$")]
    public required string Kind { get; init; }

    public Guid? TailoredCvId { get; init; }

    /// <summary>Montrer le numéro de téléphone aux visiteurs.</summary>
    [Required]
    public required bool ShowsPhone { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Kind == "portfolio" && TailoredCvId is not null)
        {
            yield return new ValidationResult("Un portfolio n'a pas de CV adapté.", [nameof(TailoredCvId)]);
        }
    }
}