namespace CvIa.Domain.Billing;

public interface ICreditAccountRepository
{
    /// <summary>Le compte de crédits de l'utilisateur, ou <c>null</c> s'il n'a encore aucun mouvement.</summary>
    Task<CreditAccount?> Find(Guid userId, CancellationToken cancellationToken);

    /// <summary>UC-025 : une réservation du compte, ou <c>null</c> si elle n'existe pas ou appartient à un autre compte.</summary>
    Task<CreditReservation?> FindReservation(Guid userId, Guid reservationId, CancellationToken cancellationToken);

    /// <summary>UC-025 : la réservation déjà faite pour cette tâche, ou <c>null</c>.</summary>
    Task<CreditReservation?> FindReservationFor(Guid userId, Guid sourceId, CancellationToken cancellationToken);

    /// <summary>UC-076 : la correction que cet admin a faite avec cette clé, ou <c>null</c>.</summary>
    Task<CreditAdjustment?> FindAdjustment(Guid adminId, string idempotencyKey, CancellationToken cancellationToken);

    /// <summary>UC-076 R9 : les crédits déjà écrits au grand livre de ce compte pour cette cause (paiement ou tâche) ; 0 s'il n'y en a pas.</summary>
    Task<int> CreditsFrom(Guid userId, CreditEntryKind kind, Guid sourceId, CancellationToken cancellationToken);

    /// <summary>UC-076 R10 : les crédits ajoutés par cet admin depuis <paramref name="since"/>, tous comptes réunis.</summary>
    Task<int> AddedBy(Guid adminId, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>
    /// UC-024 : les lots de crédits offerts du compte qui n'ont pas encore été traités à leur échéance, dans l'ordre de leur échéance.
    /// </summary>
    Task<IReadOnlyList<CreditEntry>> OpenOfferedLots(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Insère les nouveaux mouvements, réservations et fins de réservation, et écrit le solde avec la <c>version</c> lue (verrou optimiste).
    /// </summary>
    Task Save(CreditAccount account, CancellationToken cancellationToken);
}