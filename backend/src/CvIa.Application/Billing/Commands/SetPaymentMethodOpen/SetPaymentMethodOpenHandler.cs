using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.SetPaymentMethodOpen;

public sealed class SetPaymentMethodOpenHandler(IBillingCountryRepository countries, TimeProvider clock)
    : ICommandHandler<SetPaymentMethodOpenCommand, SetPaymentMethodOpenResponse>
{
    public async Task<SetPaymentMethodOpenResponse> Handle(SetPaymentMethodOpenCommand command, CancellationToken cancellationToken)
    {
        var country = await countries.Get(command.CountryCode, cancellationToken);
        var now = clock.GetUtcNow();
        var isChanged = command.IsOpen
            ? country.OpenPaymentMethod(command.Method, command.Version, command.AdminId, now)
            : country.ClosePaymentMethod(command.Method, command.ConfirmCloseTopUp, command.Version, command.AdminId, now);
        await countries.Save(country, cancellationToken);
        return new SetPaymentMethodOpenResponse(isChanged);
    }
}