using CvIa.Application.Shared;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Commands.RecordPaymentLaunch;

/// <summary>Note la référence du fournisseur sur le paiement déjà enregistré (UC-023 I1).</summary>
public sealed class RecordPaymentLaunchHandler(IPaymentRepository payments)
    : ICommandHandler<RecordPaymentLaunchCommand, RecordPaymentLaunchResponse>
{
    public async Task<RecordPaymentLaunchResponse> Handle(RecordPaymentLaunchCommand command, CancellationToken cancellationToken)
    {
        var payment = await payments.FindForSettlement(command.PaymentId, cancellationToken) ?? throw new PaymentNotFound();
        payment.Started(command.ProviderRef);
        await payments.Save(payment, cancellationToken);
        return new RecordPaymentLaunchResponse(payment.Id);
    }
}