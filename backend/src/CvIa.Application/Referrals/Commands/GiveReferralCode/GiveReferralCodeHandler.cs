using CvIa.Application.Referrals.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Referrals;

namespace CvIa.Application.Referrals.Commands.GiveReferralCode;

/// <summary>Un code déjà pris (très rare) fait échouer l'insertion : le relais d'outbox rejoue, avec un autre tirage.</summary>
public sealed class GiveReferralCodeHandler(IReferralCodeRepository referralCodes, IReferralCodes codes, TimeProvider clock)
    : ICommandHandler<GiveReferralCodeCommand, GiveReferralCodeResponse>
{
    public async Task<GiveReferralCodeResponse> Handle(GiveReferralCodeCommand command, CancellationToken cancellationToken)
    {
        if (await referralCodes.HasCode(command.UserId, cancellationToken))
        {
            return new GiveReferralCodeResponse(command.UserId, IsGiven: false);
        }

        await referralCodes.Add(ReferralCode.Give(command.UserId, codes.Next(), clock.GetUtcNow()), cancellationToken);
        return new GiveReferralCodeResponse(command.UserId, IsGiven: true);
    }
}