using CvIa.Application.Billing.Commands.SavePaymentMethodOpen;
using CvIa.Application.Billing.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;

namespace CvIa.Application.Billing.Commands.SetPaymentMethodOpen;

/// <summary>
/// UC-080 et UC-115 R1 : avant d'ouvrir un opérateur fermé, on demande à l'agrégateur s'il l'a activé, hors de toute transaction. Fermer ne
/// demande rien.
/// </summary>
public sealed class SetPaymentMethodOpenHandler(ICommandDispatcher commands, IBillingCountryRepository countries, IPaymentProviders providers)
    : ICommandHandler<SetPaymentMethodOpenCommand, SetPaymentMethodOpenResponse>
{
    public async Task<SetPaymentMethodOpenResponse> Handle(SetPaymentMethodOpenCommand command, CancellationToken cancellationToken)
    {
        if (command.IsOpen)
        {
            await EnsureActivated(command, cancellationToken);
        }

        var saved = await commands.Send(
            new SavePaymentMethodOpenCommand(
                command.AdminId, command.CountryCode, command.Method, command.IsOpen, command.ConfirmCloseTopUp, command.Version),
            cancellationToken);
        return new SetPaymentMethodOpenResponse(saved.IsChanged);
    }

    private async Task EnsureActivated(SetPaymentMethodOpenCommand command, CancellationToken cancellationToken)
    {
        var country = await countries.Get(command.CountryCode, cancellationToken);

        // Inconnu ou déjà ouvert : l'agrégat répond lui-même.
        if (country.Methods.FirstOrDefault(m => m.Method == command.Method) is not { IsOpen: false } setting)
        {
            return;
        }

        if (providers.Find(setting.Provider) is not { } provider
            || !await provider.IsActivated(command.CountryCode, command.Method, cancellationToken))
        {
            throw new PaymentMethodNotActivated();
        }
    }
}