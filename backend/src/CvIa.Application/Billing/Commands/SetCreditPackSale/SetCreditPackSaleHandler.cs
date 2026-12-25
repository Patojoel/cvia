using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.SetCreditPackSale;

public sealed class SetCreditPackSaleHandler(IBillingCountryRepository countries, TimeProvider clock)
    : ICommandHandler<SetCreditPackSaleCommand, SetCreditPackSaleResponse>
{
    public async Task<SetCreditPackSaleResponse> Handle(SetCreditPackSaleCommand command, CancellationToken cancellationToken)
    {
        var country = await countries.Get(command.CountryCode, cancellationToken);
        var now = clock.GetUtcNow();
        var isChanged = command.OnSale
            ? country.PutPackOnSale(command.PackId, command.Version, command.AdminId, now)
            : country.WithdrawPack(command.PackId, command.ConfirmCloseTopUp, command.Version, command.AdminId, now);
        await countries.Save(country, cancellationToken);
        return new SetCreditPackSaleResponse(command.PackId, isChanged);
    }
}