using CvIa.Application.Shared;

namespace CvIa.Application.Billing.Commands.GrantWelcomeBonus;

/// <summary>Offre les crédits de bienvenue à un numéro vérifié (UC-020). Envoyée par le consommateur de <c>identity.phone_number_verified</c>.</summary>
/// <param name="UserId">Le compte qui vient de prouver son numéro.</param>
/// <param name="PhoneNumberFingerprint">L'empreinte du numéro, jamais le numéro.</param>
/// <param name="CountryCode">Le pays du compte : il règle le nombre de crédits (R3).</param>
public sealed record GrantWelcomeBonusCommand(Guid UserId, byte[] PhoneNumberFingerprint, string CountryCode)
    : ICommand<GrantWelcomeBonusResponse>;