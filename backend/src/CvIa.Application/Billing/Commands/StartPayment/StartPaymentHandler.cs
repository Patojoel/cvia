using CvIa.Application.Billing.Commands.RecordPaymentLaunch;
using CvIa.Application.Billing.Commands.RequestPayment;
using CvIa.Application.Billing.Commands.SettlePayment;
using CvIa.Application.Billing.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;

namespace CvIa.Application.Billing.Commands.StartPayment;

/// <summary>
/// UC-023, en étapes validées chacune à part (I1) : le paiement est enregistré, l'encaissement est ouvert chez le fournisseur, sa référence
/// est notée, puis seulement la demande part sur le téléphone. Un fournisseur en panne ou un refus net termine le paiement en échec et rend
/// 503 (R14) ; une coupure après la demande ne perd pas le paiement, sa référence est déjà écrite.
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
            providerRef = await provider.Prepare(collection, cancellationToken);
        }
        catch (PaymentUnavailable)
        {
            await Refuse(collection.PaymentId, requested.Provider);
            throw;
        }

        try
        {
            await commands.Send(new RecordPaymentLaunchCommand(collection.PaymentId, providerRef), CancellationToken.None);
        }
        catch
        {
            // Rien n'a été demandé au téléphone.
            await Refuse(collection.PaymentId, requested.Provider);
            throw;
        }

        try
        {
            // Sans le jeton de l'appelant : son départ ne doit pas couper le débit.
            await provider.Charge(collection, providerRef, CancellationToken.None);
        }
        catch (PaymentUnavailable)
        {
            await Refuse(collection.PaymentId, requested.Provider);
            throw;
        }

        return requested.Payment;
    }

    private Task<SettlePaymentResponse> Refuse(Guid paymentId, string provider) => commands.Send(
        new SettlePaymentCommand(paymentId, provider, ProviderRef: null, PaymentOutcome.Refused, LaunchUnavailable),
        CancellationToken.None);
}