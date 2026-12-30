namespace CvIa.Domain.Billing.Payments;

/// <summary>Les demandes de paiement faites à un numéro payeur, tous comptes confondus (UC-023 R15). Le numéro lui-même n'est jamais gardé.</summary>
public interface IPayerRequests
{
    /// <summary>
    /// Les dates des demandes faites à ce numéro après <paramref name="since"/>, sauf celles qui ne sont jamais parties. Les demandes à un même
    /// numéro passent l'une après l'autre, jusqu'à la fin de la transaction.
    /// </summary>
    Task<IReadOnlyCollection<DateTimeOffset>> LockAndLoad(PayerPhoneNumber payer, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>Note la demande de ce paiement, dans la même transaction que lui.</summary>
    Task Add(PayerPhoneNumber payer, Payment payment, CancellationToken cancellationToken);
}