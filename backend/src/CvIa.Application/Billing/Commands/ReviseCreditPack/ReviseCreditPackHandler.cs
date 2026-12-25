using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.ReviseCreditPack;

public sealed class ReviseCreditPackHandler(IBillingCountryRepository countries, TimeProvider clock)
    : ICommandHandler<ReviseCreditPackCommand, ReviseCreditPackResponse>
{
    public async Task<ReviseCreditPackResponse> Handle(ReviseCreditPackCommand command, CancellationToken cancellationToken)
    {
        var country = await countries.Get(command.CountryCode, cancellationToken);
        var isRevised = country.RevisePack(
            command.PackId, command.NameFr, command.NameEn, command.Credits, command.PriceMinor, command.Position, command.Version,
            command.AdminId, clock.GetUtcNow());
        await countries.Save(country, cancellationToken);
        return new ReviseCreditPackResponse(command.PackId, isRevised);
    }
}