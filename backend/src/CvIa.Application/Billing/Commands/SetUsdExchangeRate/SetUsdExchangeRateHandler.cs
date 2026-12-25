using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.SetUsdExchangeRate;

public sealed class SetUsdExchangeRateHandler(IUsdExchangeRateRepository rates, TimeProvider clock)
    : ICommandHandler<SetUsdExchangeRateCommand, SetUsdExchangeRateResponse>
{
    public async Task<SetUsdExchangeRateResponse> Handle(SetUsdExchangeRateCommand command, CancellationToken cancellationToken)
    {
        var rate = await rates.Get(command.Currency, cancellationToken);
        var isChanged = rate.Set(command.MinorPerUsd, command.Version, command.AdminId, clock.GetUtcNow());
        await rates.Save(rate, cancellationToken);
        return new SetUsdExchangeRateResponse(isChanged);
    }
}