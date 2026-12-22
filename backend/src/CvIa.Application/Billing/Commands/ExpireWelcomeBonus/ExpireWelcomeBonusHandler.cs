using CvIa.Application.Shared;
using CvIa.Domain.Billing;

namespace CvIa.Application.Billing.Commands.ExpireWelcomeBonus;

/// <summary>
/// UC-024 : le lot échu perd ce qu'il en reste (R2, R3). Les lots suivants, pas encore traités, gardent leurs crédits (R4). Un lot déjà
/// traité, ou pas encore échu, ne change rien (R5) : la tâche peut repasser sans risque.
/// </summary>
public sealed class ExpireWelcomeBonusHandler(ICreditAccountRepository accounts, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<ExpireWelcomeBonusCommand, ExpireWelcomeBonusResponse>
{
    public async Task<ExpireWelcomeBonusResponse> Handle(ExpireWelcomeBonusCommand command, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var lots = await accounts.OpenOfferedLots(command.UserId, cancellationToken);
        var lot = lots.SingleOrDefault(l => l.Id == command.LotId);
        var account = await accounts.Find(command.UserId, cancellationToken);
        if (lot is null || lot.ExpiresAt > now || account is null)
        {
            return new ExpireWelcomeBonusResponse(command.LotId, IsProcessed: false, ExpiredCredits: 0);
        }

        var laterLots = lots.Where(l => l.Id != lot.Id).Sum(l => l.Amount);
        var expired = account.ExpireWelcomeBonus(ids.NewId(), lot, laterLots, now);
        await accounts.Save(account, cancellationToken);
        return new ExpireWelcomeBonusResponse(command.LotId, IsProcessed: true, expired);
    }
}