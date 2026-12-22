using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Commands.RequestPayment;

/// <summary>Première étape de <c>StartPayment</c> : vérifier la demande et enregistrer le paiement, avant tout encaissement (UC-023 I1).</summary>
public sealed record RequestPaymentCommand(Guid UserId, string IdempotencyKey, Guid PackId, PaymentMethod Method, string PayerNationalNumber)
    : ICommand<RequestPaymentResponse>
{
    // Le numéro qui paie est une donnée personnelle : il ne sort pas dans un journal.
    public override string ToString() => nameof(RequestPaymentCommand);
}