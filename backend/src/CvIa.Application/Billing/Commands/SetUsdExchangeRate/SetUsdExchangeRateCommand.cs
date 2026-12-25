using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.SetUsdExchangeRate;

/// <summary>Q13 : le taux de change d'une devise.</summary>
public sealed record SetUsdExchangeRateCommand(Guid AdminId, string Currency, long MinorPerUsd, int Version) : ICommand<SetUsdExchangeRateResponse>;