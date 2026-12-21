using CvIa.Application.Billing.Commands.GrantWelcomeBonus;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Billing.Subscribers;

/// <summary>
/// UC-020 : un numéro vérifié (<c>identity.phone_number_verified</c>) reçoit les crédits de bienvenue. Le relais rejoue sans risque :
/// <c>processed_events</c> garde ce consommateur (R5), et l'empreinte déjà créditée ne reçoit plus rien (R1).
/// </summary>
public sealed class WhenPhoneNumberVerified(ICommandDispatcher commands) : IIntegrationEventConsumer<PhoneNumberVerified>
{
    public string Name => "billing.grant_welcome_bonus";

    public Task Handle(PhoneNumberVerified integrationEvent, CancellationToken cancellationToken) =>
        commands.Send(
            new GrantWelcomeBonusCommand(
                integrationEvent.UserId,
                Convert.FromBase64String(integrationEvent.PhoneNumberFingerprint),
                integrationEvent.CountryCode),
            cancellationToken);
}