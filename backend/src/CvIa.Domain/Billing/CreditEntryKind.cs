namespace CvIa.Domain.Billing;

/// <summary>La nature d'un mouvement de crédits. Chaque cas d'usage de <c>Billing</c> ajoute la sienne.</summary>
public enum CreditEntryKind
{
    WelcomeBonus,
    Purchase,

    /// <summary>UC-024 : ce qui restait de crédits offerts à leur échéance (montant négatif, ou 0 si tout avait servi).</summary>
    Expiry,

    /// <summary>UC-025 : crédits retirés par une réservation.</summary>
    Debit,

    /// <summary>UC-025 : crédits rendus quand la tâche échoue.</summary>
    Refund,
}