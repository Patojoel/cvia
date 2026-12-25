using System.ComponentModel.DataAnnotations;

namespace CvIa.Api.Admin.Requests;

/// <summary>Corriger le solde d'un compte (UC-076).</summary>
public sealed record AdjustCreditsRequest
{
    /// <summary>Crédits ajoutés (positif) ou retirés (négatif), de 1 à 100.</summary>
    [Range(-100, 100)]
    public required int Amount { get; init; }

    /// <summary>Motif : task_refund, uncredited_payment, commercial_gesture ou error_reversal.</summary>
    [Required]
    [RegularExpression("^(task_refund|uncredited_payment|commercial_gesture|error_reversal)$")]
    public required string Reason { get; init; }

    /// <summary>
    /// Le paiement (<c>uncredited_payment</c>) ou la tâche (<c>task_refund</c>) réparé, choisi dans la fiche de support ; null pour les autres
    /// motifs. Une même cause ne se corrige qu'une fois.
    /// </summary>
    public Guid? SourceId { get; init; }

    /// <summary>Commentaire interne, de 10 à 500 caractères, sans numéro, adresse ni nom. Le candidat ne le voit pas.</summary>
    [Required]
    [MaxLength(500)]
    [RegularExpression(@"^\s*(?:\S\s*){10,}$", MatchTimeoutInMilliseconds = 200)]
    public required string Comment { get; init; }

    // Le texte libre ne sort dans aucun journal technique.
    public override string ToString() => nameof(AdjustCreditsRequest);
}