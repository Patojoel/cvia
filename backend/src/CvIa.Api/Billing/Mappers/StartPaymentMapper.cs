using CvIa.Api.Billing.Requests;
using CvIa.Application.Billing.Commands.StartPayment;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Api.Billing.Mappers;

internal static class StartPaymentMapper
{
    public static StartPaymentCommand ToCommand(string idempotencyKey, StartPaymentRequest body, ICurrentUser user) =>
        new(user.UserId, idempotencyKey, body.PackId, body.Credits, body.PriceMinor, MethodOf(body.Method), body.PayerNationalNumber);

    // La validation de la requête n'a laissé passer que les deux codes connus.
    private static PaymentMethod MethodOf(string code) =>
        PaymentMethodCodes.TryParse(code, out var method) ? method : throw new ArgumentOutOfRangeException(nameof(code));
}