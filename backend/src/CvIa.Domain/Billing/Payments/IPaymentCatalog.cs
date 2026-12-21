namespace CvIa.Domain.Billing.Payments;

/// <summary>Les réglages de paiement d'un pays, relus en base au moment de payer (UC-023 R2, R4).</summary>
public interface IPaymentCatalog
{
    /// <summary>Le pack de ce pays avec son prix et sa devise, ou <c>null</c> s'il n'existe pas dans ce pays.</summary>
    Task<PaymentPack?> FindPack(Guid packId, string countryCode, CancellationToken cancellationToken);

    /// <summary>Le fournisseur de ce moyen de paiement dans ce pays, ou <c>null</c> s'il n'y est pas ouvert.</summary>
    Task<string?> ProviderFor(string countryCode, PaymentMethod method, CancellationToken cancellationToken);
}