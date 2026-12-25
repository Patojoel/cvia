using CvIa.Application.Referrals.Commands.GiveReferralCode;
using CvIa.Application.Referrals.Commands.LinkReferral;
using CvIa.Application.Shared;
using CvIa.Domain.Identity;

namespace CvIa.Application.Referrals.Subscribers;

/// <summary>UC-105 R1 : un nouveau compte (<c>identity.user_registered</c>) reçoit son code.</summary>
public sealed class WhenUserRegisteredGiveCode(ICommandDispatcher commands) : IIntegrationEventConsumer<UserRegistered>
{
    public string Name => "referrals.give_code";

    public Task Handle(UserRegistered integrationEvent, CancellationToken cancellationToken) =>
        commands.Send(new GiveReferralCodeCommand(integrationEvent.UserId), cancellationToken);
}

/// <summary>UC-105 R2 : un nouveau compte venu avec un code est rattaché à son parrain.</summary>
public sealed class WhenUserRegisteredLinkReferral(ICommandDispatcher commands) : IIntegrationEventConsumer<UserRegistered>
{
    public string Name => "referrals.link";

    public Task Handle(UserRegistered integrationEvent, CancellationToken cancellationToken) => string.IsNullOrWhiteSpace(integrationEvent.ReferralCode)
        ? Task.CompletedTask
        : commands.Send(new LinkReferralCommand(integrationEvent.UserId, integrationEvent.ReferralCode), cancellationToken);
}