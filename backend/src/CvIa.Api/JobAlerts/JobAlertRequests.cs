using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.JobAlerts;

/// <summary>UC-103 : ce que le candidat veut recevoir.</summary>
public sealed record SaveJobAlertRequest
{
    /// <summary>Le métier à chercher, choisi dans le CV ou écrit par le candidat.</summary>
    [Required]
    [MaxLength(100)]
    public required string Job { get; init; }

    /// <summary>La ville, ou vide pour tout le pays du compte.</summary>
    [Required(AllowEmptyStrings = true)]
    [MaxLength(80)]
    public required string Town { get; init; }

    /// <summary>cdi, cdd, internship, freelance, temporary, ou vide pour tout contrat.</summary>
    [Required(AllowEmptyStrings = true)]
    [RegularExpression("^(cdi|cdd|internship|freelance|temporary)$")]
    public required string ContractType { get; init; }

    /// <summary>close : proches et très proches du CV ; very_close : seulement les très proches.</summary>
    [Required]
    [RegularExpression("^(close|very_close)$")]
    public required string MinLevel { get; init; }
}

/// <summary>UC-121 A3 : acheter les autres offres de la nuit d'une alerte. L'id de la recherche vient du front (UUID v7).</summary>
public sealed record ObtainAlertOffersRequest : IValidatableObject
{
    [Required]
    public required Guid Id { get; init; }

    /// <summary>Combien d'offres prendre, 20 au plus. On ne paie que celles qui sont données.</summary>
    [Required]
    [Range(1, 20)]
    public required int Offers { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Id == Guid.Empty)
        {
            yield return new ValidationResult("L'identifiant de la recherche est obligatoire.", [nameof(Id)]);
        }
    }
}