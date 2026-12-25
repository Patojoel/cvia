using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.SetWelcomeBonus;

/// <summary>UC-081 : les crédits de bienvenue d'un pays.</summary>
public sealed record SetWelcomeBonusCommand(Guid AdminId, string CountryCode, int Credits, int Version) : ICommand<SetWelcomeBonusResponse>;