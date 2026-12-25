using CvIa.Application.Billing.Commands.RecordPaymentLaunch;
using CvIa.Application.Billing.Commands.RequestPayment;
using CvIa.Application.Billing.Commands.SettlePayment;
using CvIa.Application.Billing.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Commands.StartPayment;

/// <summary>
/// UC-023, en trois étapes validées chacune à part (I1) : le paiement est enregistré, puis l'encaissement est demandé hors de toute
/// transaction, puis la référence du fournisseur est notée. Un fournisseur en panne termine le paiement en échec et rend 503 (R14) ;
/// une réponse du fournisseur retrouve toujours le paiement, même si la dernière étape n'a pas eu lieu.
/// </summary>
public sealed class StartPaymentHandler(ICommandDispatcher commands, IPaymentProviders providers)
    : ICommandHandler<StartPaymentCommand, StartPaymentResponse>
{
    /// <summary>Qui termine un paiement dont l'encaissement n'a pas pu partir.</summary>
    public const string LaunchUnavailable = "launch:unavailable";

    public async Task<StartPaymentResponse> Handle(StartPaymentCommand command, CancellationToken cancellationToken)
    {
        var requested = await commands.Send(
            new RequestPaymentCommand(
                command.UserId, command.IdempotencyKey, command.PackId, command.ShownCredits, command.ShownAmountMinor, command.Method,
                command.PayerNationalNumber),
            cancellationToken);
        if (requested.Collection is not { } collection)
        {
            return requested.Payment;
        }

        var provider = providers.Find(requested.Provider) ?? throw new PaymentUnavailable();
        string providerRef;
        try
        {
            providerRef = await provider.RequestCollection(collection, cancellationToken);
        }
        catch (PaymentUnavailable)
        {
            await commands.Send(
                new SettlePaymentCommand(collection.PaymentId, requested.Provider, PaymentOutcome.Refused, LaunchUnavailable),
                CancellationToken.None);
            throw;
        }

        await commands.Send(new RecordPaymentLaunchCommand(collection.PaymentId, providerRef), CancellationToken.None);
        return requested.Payment;
    }
}