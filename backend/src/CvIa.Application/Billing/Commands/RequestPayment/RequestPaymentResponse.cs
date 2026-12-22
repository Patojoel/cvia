using CvIa.Application.Billing.Commands.StartPayment;
using CvIa.Application.Billing.Ports;

namespace CvIa.Application.Billing.Commands.RequestPayment;

/// <summary>Le paiement enregistré, et l'encaissement à lancer : <c>null</c> pour un rejeu de la clé, déjà lancé (UC-023 R7).</summary>
/// <param name="Payment">Ce que rend <c>StartPayment</c>.</param>
/// <param name="Provider">Le fournisseur du paiement.</param>
/// <param name="Collection">L'encaissement à demander ; le numéro payeur n'existe qu'en mémoire (R5).</param>
public sealed record RequestPaymentResponse(StartPaymentResponse Payment, string Provider, PaymentCollectionRequest? Collection)
{
    public override string ToString() => nameof(RequestPaymentResponse);
}