using CvIa.Application.Shared;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;

namespace CvIa.Application.Billing.Commands.ReserveCredits;

/// <summary>
/// UC-025 : réserve les crédits d'une tâche, offerts d'abord (R1) ; solde trop bas : <c>INSUFFICIENT_CREDITS</c> (R2). Une tâche ne
/// réserve qu'une fois : la même demande rend la même réservation (R7).
/// </summary>
public sealed class ReserveCreditsHandler(ICreditAccountRepository accounts, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<ReserveCreditsCommand, ReserveCreditsResponse>
{
    public async Task<ReserveCreditsResponse> Handle(ReserveCreditsCommand command, CancellationToken cancellationToken)
    {
        var account = await accounts.Find(command.UserId, cancellationToken) ?? throw new InsufficientCredits();
        var existing = await accounts.FindReservationFor(command.UserId, command.SourceId, cancellationToken);
        if (existing is not null)
        {
            return new ReserveCreditsResponse(existing.Id, existing.Credits, account.Available);
        }

        var reservation = account.Reserve(ids.NewId(), ids.NewId(), command.SourceId, command.Credits, clock.GetUtcNow());
        await accounts.Save(account, cancellationToken);
        return new ReserveCreditsResponse(reservation.Id, reservation.Credits, account.Available);
    }
}