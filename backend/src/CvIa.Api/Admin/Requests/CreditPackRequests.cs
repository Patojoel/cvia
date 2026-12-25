using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Admin.Requests;

/// <summary>Créer un pack pour un pays (UC-077). Il est créé hors vente.</summary>
public sealed record AddCreditPackRequest : IValidatableObject
{
    /// <summary>UUID v7 généré par le front.</summary>
    public required Guid Id { get; init; }

    /// <summary>Nom en français, 1 à 40 caractères.</summary>
    [Required]
    [MaxLength(40)]
    public required string NameFr { get; init; }

    /// <summary>Nom en anglais, 1 à 40 caractères.</summary>
    [Required]
    [MaxLength(40)]
    public required string NameEn { get; init; }

    /// <summary>De 1 à 1 000 crédits.</summary>
    public required int Credits { get; init; }

    /// <summary>Prix strictement positif, dans la plus petite unité de la devise du pays.</summary>
    public required long PriceMinor { get; init; }

    /// <summary>La version lue des réglages de recharge du pays.</summary>
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Id == Guid.Empty)
        {
            yield return new ValidationResult("L'identifiant du pack est obligatoire.", [nameof(Id)]);
        }
    }
}

/// <summary>Modifier un pack (UC-078).</summary>
public sealed record ReviseCreditPackRequest
{
    /// <summary>Nom en français, 1 à 40 caractères.</summary>
    [Required]
    [MaxLength(40)]
    public required string NameFr { get; init; }

    /// <summary>Nom en anglais, 1 à 40 caractères.</summary>
    [Required]
    [MaxLength(40)]
    public required string NameEn { get; init; }

    /// <summary>De 1 à 1 000 crédits.</summary>
    public required int Credits { get; init; }

    /// <summary>Prix strictement positif, dans la plus petite unité de la devise du pays.</summary>
    public required long PriceMinor { get; init; }

    /// <summary>Ordre d'affichage, à partir de 1 ; les autres packs se décalent.</summary>
    [Range(1, 1000)]
    public required int Position { get; init; }

    /// <summary>La version lue des réglages de recharge du pays.</summary>
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }
}

/// <summary>Mettre un pack en avant, ou aucun (UC-078 R3).</summary>
public sealed record FeatureCreditPackRequest
{
    /// <summary>Le pack mis en avant, ou <c>null</c> pour aucun.</summary>
    public required Guid? PackId { get; init; }

    /// <summary>La version lue des réglages de recharge du pays.</summary>
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }
}

/// <summary>Retirer un pack de la vente, ou l'y remettre (UC-079).</summary>
public sealed record SetCreditPackSaleRequest
{
    /// <summary>Proposé aux candidats.</summary>
    public required bool OnSale { get; init; }

    /// <summary>Vrai quand l'admin accepte de fermer la recharge du pays (retrait du dernier pack en vente).</summary>
    public required bool ConfirmCloseTopUp { get; init; }

    /// <summary>La version lue des réglages de recharge du pays.</summary>
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }
}