using CvIa.Application.Shared;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;

namespace CvIa.Application.Billing.Commands.SpendCredits;

public sealed class SpendCreditsHandler(ICreditAccountRepository accounts, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<SpendCreditsCommand, SpendCreditsResponse>
{
    public async Task<SpendCreditsResponse> Handle(SpendCreditsCommand command, CancellationToken cancellationToken)
    {
        var account = await accounts.Find(command.UserId, cancellationToken) ?? throw new InsufficientCredits();
        var reservation = account.Spend(ids.NewId(), ids.NewId(), command.SourceId, command.Credits, clock.GetUtcNow());
        await accounts.Save(account, cancellationToken);
        return new SpendCreditsResponse(reservation.Id, account.Available);
    }
}