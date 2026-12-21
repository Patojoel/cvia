using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.GrantWelcomeBonus;

/// <summary>UC-020 : une fois par numéro (R1), le nombre de crédits du pays du compte (R3), avec leur échéance (R4).</summary>
public sealed class GrantWelcomeBonusHandler(
    ICreditAccountRepository accounts,
    IWelcomeBonusGrants grants,
    IWelcomeBonusSettings settings,
    IIdGenerator ids,
    TimeProvider clock) : ICommandHandler<GrantWelcomeBonusCommand, GrantWelcomeBonusResponse>
{
    public async Task<GrantWelcomeBonusResponse> Handle(GrantWelcomeBonusCommand command, CancellationToken cancellationToken)
    {
        if (await grants.HasBeenGranted(command.PhoneNumberFingerprint, cancellationToken))
        {
            return new GrantWelcomeBonusResponse(command.UserId, 0, IsGranted: false);
        }

        var credits = await settings.CreditsFor(command.CountryCode, cancellationToken);
        if (credits <= 0)
        {
            return new GrantWelcomeBonusResponse(command.UserId, 0, IsGranted: false);
        }

        var now = clock.GetUtcNow();
        var account = await accounts.Find(command.UserId, cancellationToken) ?? CreditAccount.Open(command.UserId);
        account.GrantWelcomeBonus(ids.NewId(), credits, now);
        await grants.Add(command.PhoneNumberFingerprint, now, cancellationToken);
        await accounts.Save(account, cancellationToken);
        return new GrantWelcomeBonusResponse(command.UserId, credits, IsGranted: true);
    }
}