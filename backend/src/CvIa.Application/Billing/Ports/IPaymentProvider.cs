using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Ports;

/// <summary>L'encaissement demandé au fournisseur. Notre id de paiement lui sert de référence : sa réponse le rappelle.</summary>
/// <param name="PaymentId">Notre id de paiement, référence chez le fournisseur.</param>
/// <param name="AmountMinor">Montant figé, dans la plus petite unité de la devise.</param>
/// <param name="Currency">Devise ISO 4217.</param>
/// <param name="CountryCode">Le pays de l'opérateur, celui du compte.</param>
/// <param name="Method">Le moyen de paiement choisi.</param>
/// <param name="PayerPhoneNumber">Le numéro qui paie, en E.164 ; il n'est jamais stocké chez nous (UC-023 R5).</param>
public sealed record PaymentCollectionRequest(
    Guid PaymentId, long AmountMinor, string Currency, string CountryCode, PaymentMethod Method, string PayerPhoneNumber)
{
    // Le numéro qui paie est une donnée personnelle : il ne sort pas dans un journal.
    public override string ToString() => $"PaymentCollectionRequest {{ PaymentId = {PaymentId}, PayerPhoneNumber = [redacted] }}";
}

/// <summary>Le contenu utile d'un webhook dont la signature a été vérifiée.</summary>
/// <param name="PaymentId">Le paiement visé.</param>
/// <param name="ProviderRef">La référence du fournisseur dont parle le message.</param>
/// <param name="Outcome">Confirmé avec le montant encaissé, ou refusé.</param>
public sealed record PaymentNotification(Guid PaymentId, string ProviderRef, PaymentOutcome Outcome);

/// <summary>
/// Un fournisseur de paiement (PRD §6) : agrégateur réel, ou simulateur en développement et en test. Aucun type de son SDK ne sort
/// de son adapter.
/// </summary>
public interface IPaymentProvider
{
    /// <summary>Nom stable, écrit dans <c>payment_methods.provider</c> (ex. <c>simulator</c>).</summary>
    string Name { get; }

    /// <summary>UC-115 R1 : vrai s'il encaisse aujourd'hui par cet opérateur dans ce pays. Panne : <c>PaymentUnavailable</c>.</summary>
    Task<bool> IsActivated(string countryCode, PaymentMethod method, CancellationToken cancellationToken);

    /// <summary>Ouvre l'encaissement chez le fournisseur et rend sa référence ; rien n'est débité. Panne : <c>PaymentUnavailable</c>.</summary>
    Task<string> Prepare(PaymentCollectionRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Envoie la demande de validation au téléphone. Refus net : <c>PaymentUnavailable</c>. Sans certitude (coupure, délai), la méthode
    /// se termine normalement : l'état se relira.
    /// </summary>
    Task Charge(PaymentCollectionRequest request, string providerRef, CancellationToken cancellationToken);

    /// <summary>L'état redemandé au fournisseur (UC-023 R8, R11) ; <c>null</c> tant qu'il n'a pas de réponse.</summary>
    Task<PaymentOutcome?> GetOutcome(Guid paymentId, string providerRef, CancellationToken cancellationToken);

    /// <summary>
    /// Vérifie la signature d'un webhook et le lit ; l'adapter peut redemander l'état au fournisseur. Signature fausse :
    /// <c>PaymentWebhookInvalid</c>. <c>null</c> : message accepté, mais rien à terminer pour l'instant.
    /// </summary>
    Task<PaymentNotification?> ReadNotification(IReadOnlyDictionary<string, string> headers, byte[] body, CancellationToken cancellationToken);
}

/// <summary>Le routeur des fournisseurs (PRD §6) : celui que nomme le réglage du pays, ou <c>null</c> s'il n'est pas branché.</summary>
public interface IPaymentProviders
{
    IPaymentProvider? Find(string name);
}