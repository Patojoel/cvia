using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Admin.Requests;

/// <summary>Ouvrir ou fermer un moyen de paiement (UC-080).</summary>
public sealed record SetPaymentMethodRequest
{
    /// <summary>Proposé aux candidats.</summary>
    public required bool IsOpen { get; init; }

    /// <summary>Vrai quand l'admin accepte de fermer la recharge du pays (fermeture du dernier moyen).</summary>
    public required bool ConfirmCloseTopUp { get; init; }

    /// <summary>La version lue des réglages de recharge du pays.</summary>
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }
}

/// <summary>Régler les crédits de bienvenue d'un pays (UC-081).</summary>
public sealed record SetWelcomeBonusRequest
{
    /// <summary>De 0 à 20.</summary>
    public required int Credits { get; init; }

    /// <summary>La version lue des réglages de recharge du pays.</summary>
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }
}

/// <summary>Régler la langue par défaut d'un pays (UC-081).</summary>
public sealed record SetDefaultLanguageRequest
{
    /// <summary><c>fr</c> ou <c>en</c>.</summary>
    [Required]
    [RegularExpression("^(fr|en)$")]
    public required string Language { get; init; }

    /// <summary>La version lue de la langue du pays.</summary>
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }
}

/// <summary>Régler le taux d'une devise (Q13).</summary>
public sealed record SetUsdRateRequest
{
    /// <summary>Unités mineures de la devise pour 1 USD, de 1 à 1 000 000 000.</summary>
    public required long MinorPerUsd { get; init; }

    /// <summary>La version lue du taux, 0 s'il n'y en a pas encore.</summary>
    [Range(0, int.MaxValue)]
    public required int Version { get; init; }
}