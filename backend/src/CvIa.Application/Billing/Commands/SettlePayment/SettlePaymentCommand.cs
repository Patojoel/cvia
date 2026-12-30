using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Commands.SettlePayment;

/// <summary>La réponse d'un fournisseur sur un paiement : webhook signé ou état redemandé (UC-023 R8).</summary>
/// <param name="PaymentId">Le paiement visé.</param>
/// <param name="Provider">Le fournisseur qui répond : il doit être celui du paiement.</param>
/// <param name="ProviderRef">La référence dont parle la réponse ; <c>null</c> quand c'est nous qui terminons le paiement.</param>
/// <param name="Outcome">Confirmé avec le montant encaissé, ou refusé.</param>
/// <param name="CompletedBy">Qui apporte la réponse, gardé dans l'étape terminée (ex. <c>provider:simulator</c>).</param>
public sealed record SettlePaymentCommand(Guid PaymentId, string Provider, string? ProviderRef, PaymentOutcome Outcome, string CompletedBy)
    : ICommand<SettlePaymentResponse>, IRetriedOnConcurrencyConflict;