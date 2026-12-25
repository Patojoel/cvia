using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Commands.StartPayment;

/// <summary>
/// <see cref="ShownCredits"/> et <see cref="ShownAmountMinor"/> : ce que le candidat a vu, seulement pour refuser un pack changé entre-temps
/// (UC-078 R4) ; le montant débité reste celui de la base.
/// </summary>
public sealed record StartPaymentCommand(
    Guid UserId, string IdempotencyKey, Guid PackId, int ShownCredits, long ShownAmountMinor, PaymentMethod Method, string PayerNationalNumber)
    : ICommand<StartPaymentResponse>, ICommandInSteps
{
    // Le numéro qui paie est une donnée personnelle : il ne sort pas dans un journal.
    public override string ToString() => nameof(StartPaymentCommand);
}