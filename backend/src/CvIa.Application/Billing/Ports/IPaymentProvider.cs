using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Ports;

/// <summary>L'encaissement demandé au fournisseur. Notre id de paiement lui sert de référence : sa réponse le rappelle.</summary>
/// <param name="PaymentId">Notre id de paiement, référence chez le fournisseur.</param>
/// <param name="AmountMinor">Montant figé, dans la plus petite unité de la devise.</param>
/// <param name="Currency">Devise ISO 4217.</param>
/// <param name="Method">Le moyen de paiement choisi.</param>
/// <param name="PayerPhoneNumber">Le numéro qui paie, en E.164 ; il n'est jamais stocké chez nous (UC-023 R5).</param>
public sealed record PaymentCollectionRequest(Guid PaymentId, long AmountMinor, string Currency, PaymentMethod Method, string PayerPhoneNumber);

/// <summary>Le contenu utile d'un webhook dont la signature a été vérifiée.</summary>
public sealed record PaymentNotification(Guid PaymentId, PaymentOutcome Outcome);

/// <summary>
/// Un fournisseur de paiement (PRD §6) : agrégateur réel, ou simulateur en développement et en test. Aucun type de son SDK ne sort
/// de son adapter.
/// </summary>
public interface IPaymentProvider
{
    /// <summary>Nom stable, écrit dans <c>payment_methods.provider</c> (ex. <c>simulator</c>).</summary>
    string Name { get; }

    /// <summary>Lance l'encaissement (message de validation sur le téléphone) et rend la référence du fournisseur. Panne : <c>PaymentUnavailable</c>.</summary>
    Task<string> RequestCollection(PaymentCollectionRequest request, CancellationToken cancellationToken);

    /// <summary>L'état redemandé au fournisseur (UC-023 R8, R11) ; <c>null</c> tant qu'il n'a pas de réponse.</summary>
    Task<PaymentOutcome?> GetOutcome(Guid paymentId, string providerRef, CancellationToken cancellationToken);

    /// <summary>Vérifie la signature d'un webhook et le lit. Signature fausse ou corps illisible : <c>PaymentWebhookInvalid</c>.</summary>
    PaymentNotification ReadNotification(IReadOnlyDictionary<string, string> headers, byte[] body);
}

/// <summary>Le routeur des fournisseurs (PRD §6) : celui que nomme le réglage du pays, ou <c>null</c> s'il n'est pas branché.</summary>
public interface IPaymentProviders
{
    IPaymentProvider? Find(string name);
}