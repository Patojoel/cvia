using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Commands.StartPayment;

public sealed record StartPaymentCommand(Guid UserId, string IdempotencyKey, Guid PackId, PaymentMethod Method, string PayerNationalNumber)
    : ICommand<StartPaymentResponse>, ICommandInSteps
{
    // Le numéro qui paie est une donnée personnelle : il ne sort pas dans un journal.
    public override string ToString() => nameof(StartPaymentCommand);
}