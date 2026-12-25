using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.GrantReferralBonus;

/// <summary>UC-106 : la base n'accepte qu'un bonus par cause (<c>ux_credit_entries_kind_source</c>) : un message rejoué ne crédite pas deux fois.</summary>
public sealed class GrantReferralBonusHandler(ICreditAccountRepository accounts, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<GrantReferralBonusCommand, GrantReferralBonusResponse>
{
    public async Task<GrantReferralBonusResponse> Handle(GrantReferralBonusCommand command, CancellationToken cancellationToken)
    {
        var account = await accounts.Find(command.UserId, cancellationToken) ?? CreditAccount.Open(command.UserId);
        account.GrantReferralBonus(ids.NewId(), command.Credits, command.SourceId, clock.GetUtcNow());
        await accounts.Save(account, cancellationToken);
        return new GrantReferralBonusResponse(command.UserId, command.Credits);
    }
}