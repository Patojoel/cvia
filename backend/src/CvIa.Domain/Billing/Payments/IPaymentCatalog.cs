namespace CvIa.Domain.Billing.Payments;

/// <summary>Les réglages de paiement d'un pays, relus en base au moment de payer (UC-023 R2, R4).</summary>
public interface IPaymentCatalog
{
    /// <summary>Le pack <b>en vente</b> de ce pays avec son prix et sa devise, ou <c>null</c>.</summary>
    Task<PaymentPack?> FindPack(Guid packId, string countryCode, CancellationToken cancellationToken);

    /// <summary>Vrai si ce pays a ce pack, en vente ou non (UC-079 : un pack retiré se dit autrement qu'un pack inconnu).</summary>
    Task<bool> HasPack(Guid packId, string countryCode, CancellationToken cancellationToken);

    /// <summary>Le fournisseur de ce moyen de paiement dans ce pays, ou <c>null</c> s'il n'y est pas ouvert.</summary>
    Task<string?> ProviderFor(string countryCode, PaymentMethod method, CancellationToken cancellationToken);
}