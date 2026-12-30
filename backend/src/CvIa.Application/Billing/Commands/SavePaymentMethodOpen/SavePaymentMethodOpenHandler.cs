using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.SavePaymentMethodOpen;

public sealed class SavePaymentMethodOpenHandler(IBillingCountryRepository countries, TimeProvider clock)
    : ICommandHandler<SavePaymentMethodOpenCommand, SavePaymentMethodOpenResponse>
{
    public async Task<SavePaymentMethodOpenResponse> Handle(SavePaymentMethodOpenCommand command, CancellationToken cancellationToken)
    {
        var country = await countries.Get(command.CountryCode, cancellationToken);
        var now = clock.GetUtcNow();
        var isChanged = command.IsOpen
            ? country.OpenPaymentMethod(command.Method, command.Version, command.AdminId, now)
            : country.ClosePaymentMethod(command.Method, command.ConfirmCloseTopUp, command.Version, command.AdminId, now);
        await countries.Save(country, cancellationToken);
        return new SavePaymentMethodOpenResponse(isChanged);
    }
}