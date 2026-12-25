using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Admin.Requests;

/// <summary>Retrouver un compte (UC-074) : un numéro complet, un e-mail complet ou un identifiant, un seul des trois.</summary>
public sealed record SearchAccountsRequest : IValidatableObject
{
    /// <summary>Numéro international (« + ») ou national, avec <see cref="CountryCode"/>.</summary>
    [MaxLength(20)]
    public string? PhoneNumber { get; init; }

    /// <summary>Pays d'un numéro national (ex. CM).</summary>
    [RegularExpression("^[A-Z]{2}$")]
    public string? CountryCode { get; init; }

    /// <summary>E-mail vérifié du compte.</summary>
    [MaxLength(254)]
    public string? Email { get; init; }

    /// <summary>Identifiant du compte.</summary>
    public Guid? UserId { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var criteria = (PhoneNumber is null ? 0 : 1) + (Email is null ? 0 : 1) + (UserId is null ? 0 : 1);
        if (criteria != 1)
        {
            yield return new ValidationResult(
                "Donnez un seul critère : phoneNumber, email ou userId.", [nameof(PhoneNumber), nameof(Email), nameof(UserId)]);
        }
    }

    // Numéro et e-mail ne sortent dans aucun journal.
    public override string ToString() => nameof(SearchAccountsRequest);
}