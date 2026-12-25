using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.SetWelcomeBonus;

public sealed class SetWelcomeBonusHandler(IBillingCountryRepository countries, TimeProvider clock)
    : ICommandHandler<SetWelcomeBonusCommand, SetWelcomeBonusResponse>
{
    public async Task<SetWelcomeBonusResponse> Handle(SetWelcomeBonusCommand command, CancellationToken cancellationToken)
    {
        var country = await countries.Get(command.CountryCode, cancellationToken);
        var isChanged = country.SetWelcomeBonus(command.Credits, command.Version, command.AdminId, clock.GetUtcNow());
        await countries.Save(country, cancellationToken);
        return new SetWelcomeBonusResponse(isChanged);
    }
}