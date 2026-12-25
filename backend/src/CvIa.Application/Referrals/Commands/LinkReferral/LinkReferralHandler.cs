using CvIa.Application.Shared;
using CvIa.Domain.Referrals;

namespace CvIa.Application.Referrals.Commands.LinkReferral;

/// <summary>Un code inconnu n'est pas une erreur : l'inscription a déjà réussi, le compte n'a simplement pas de parrain.</summary>
public sealed class LinkReferralHandler(IReferralCodeRepository codes, IReferralRepository referrals, TimeProvider clock)
    : ICommandHandler<LinkReferralCommand, LinkReferralResponse>
{
    public async Task<LinkReferralResponse> Handle(LinkReferralCommand command, CancellationToken cancellationToken)
    {
        if (await referrals.FindOfReferred(command.UserId, cancellationToken) is not null
            || await codes.OwnerOf(ReferralRules.Normalize(command.Code), cancellationToken) is not { } referrerId
            || Referral.Link(command.UserId, referrerId, clock.GetUtcNow()) is not { } referral)
        {
            return new LinkReferralResponse(command.UserId, IsLinked: false);
        }

        await referrals.Save(referral, cancellationToken);
        return new LinkReferralResponse(command.UserId, IsLinked: true);
    }
}