using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.AddCreditPack;

public sealed class AddCreditPackHandler(IBillingCountryRepository countries, TimeProvider clock)
    : ICommandHandler<AddCreditPackCommand, AddCreditPackResponse>
{
    public async Task<AddCreditPackResponse> Handle(AddCreditPackCommand command, CancellationToken cancellationToken)
    {
        var country = await countries.Get(command.CountryCode, cancellationToken);
        var isAdded = country.AddPack(
            command.PackId, command.NameFr, command.NameEn, command.Credits, command.PriceMinor, command.Version, command.AdminId,
            clock.GetUtcNow());
        await countries.Save(country, cancellationToken);
        return new AddCreditPackResponse(command.PackId, isAdded ? country.Version + 1 : country.Version);
    }
}