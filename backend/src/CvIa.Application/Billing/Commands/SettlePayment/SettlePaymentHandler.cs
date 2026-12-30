using CvIa.Application.Billing.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Commands.SettlePayment;

/// <summary>
/// UC-023 : termine le paiement avec la réponse de <b>son</b> fournisseur (R8). Un paiement inconnu ou d'un autre fournisseur donne
/// la même réponse, 404. Déjà terminé : rien n'est écrit (R10). Une réponse sur une autre référence est ignorée.
/// </summary>
public sealed class SettlePaymentHandler(IPaymentRepository payments, IPaymentAlerts alerts, TimeProvider clock)
    : ICommandHandler<SettlePaymentCommand, SettlePaymentResponse>
{
    public async Task<SettlePaymentResponse> Handle(SettlePaymentCommand command, CancellationToken cancellationToken)
    {
        var payment = await payments.FindForSettlement(command.PaymentId, cancellationToken);
        if (payment is null || payment.Provider != command.Provider)
        {
            throw new PaymentNotFound();
        }

        if (!payment.Concerns(command.ProviderRef))
        {
            if (command.Outcome.IsConfirmed)
            {
                alerts.PaidWithoutCredit(payment.Id);
            }
            else
            {
                alerts.AnswerForAnotherReference(payment.Id);
            }

            return new SettlePaymentResponse(payment.Id, IsSettled: false);
        }

        var settled = payment.Settle(command.Outcome, command.CompletedBy, clock.GetUtcNow());
        if (settled)
        {
            await payments.Save(payment, cancellationToken);
        }

        if (payment.IsPaidWithoutCredit(command.Outcome))
        {
            alerts.PaidWithoutCredit(payment.Id);
        }

        return new SettlePaymentResponse(payment.Id, settled);
    }
}