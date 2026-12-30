namespace CvIa.Domain.Billing.Payments;

public interface IPaymentRepository
{
    /// <summary>
    /// Les demandes de paiement d'un même compte passent l'une après l'autre, jusqu'à la fin de la transaction. À appeler avant de lire :
    /// sinon deux demandes simultanées ne se voient pas, et le payeur est débité deux fois (R6, R7).
    /// </summary>
    Task WaitForTurn(Guid userId, CancellationToken cancellationToken);

    /// <summary>Le paiement de ce compte créé avec cette clé d'idempotence, ou <c>null</c> (R7).</summary>
    Task<Payment?> FindByIdempotencyKey(Guid userId, string idempotencyKey, CancellationToken cancellationToken);

    /// <summary>UC-076 R9 : les crédits du pack de ce paiement, ou <c>null</c> s'il n'est pas à ce compte.</summary>
    Task<int?> CreditsOf(Guid userId, Guid paymentId, CancellationToken cancellationToken);

    /// <summary>Vrai si ce compte a un paiement sans fin demandé après <paramref name="since"/> (R6).</summary>
    Task<bool> HasPendingSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>
    /// Un paiement par son id, sans compte : seulement pour la réponse d'un fournisseur (webhook signé, état redemandé), jamais
    /// pour une requête d'utilisateur.
    /// </summary>
    Task<Payment?> FindForSettlement(Guid paymentId, CancellationToken cancellationToken);

    /// <summary>Insère un paiement neuf, ou sa fin, avec la <c>version</c> lue (verrou optimiste).</summary>
    Task Save(Payment payment, CancellationToken cancellationToken);
}