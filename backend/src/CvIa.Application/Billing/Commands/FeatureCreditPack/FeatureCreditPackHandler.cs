using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.FeatureCreditPack;

public sealed class FeatureCreditPackHandler(IBillingCountryRepository countries, TimeProvider clock)
    : ICommandHandler<FeatureCreditPackCommand, FeatureCreditPackResponse>
{
    public async Task<FeatureCreditPackResponse> Handle(FeatureCreditPackCommand command, CancellationToken cancellationToken)
    {
        var country = await countries.Get(command.CountryCode, cancellationToken);
        var isChanged = country.FeaturePack(command.PackId, command.Version, command.AdminId, clock.GetUtcNow());
        await countries.Save(country, cancellationToken);
        return new FeatureCreditPackResponse(command.PackId, isChanged);
    }
}