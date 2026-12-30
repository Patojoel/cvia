using CvIa.Application.Shared;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;

namespace CvIa.Application.Billing.Commands.DebitReservedCredits;

/// <summary>UC-025 R3, R6 : termine la réservation en débit, au prix final s'il est donné ; réservation absente ou d'un autre compte : 404.</summary>
public sealed class DebitReservedCreditsHandler(ICreditAccountRepository accounts, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<DebitReservedCreditsCommand, DebitReservedCreditsResponse>
{
    public async Task<DebitReservedCreditsResponse> Handle(DebitReservedCreditsCommand command, CancellationToken cancellationToken)
    {
        var reservation = await accounts.FindReservation(command.UserId, command.ReservationId, cancellationToken) ?? throw new CreditReservationNotFound();
        var account = await accounts.Find(command.UserId, cancellationToken) ?? throw new CreditReservationNotFound();
        var now = clock.GetUtcNow();
        var debited = command.Price is { } price
            // Un prix baissé ou monté entre la demande et la fin ne prend jamais plus que ce qui a été réservé.
            ? account.Debit(reservation, Math.Min(price, reservation.Credits), ids.NewId(), ids.NewId(), await accounts.OfferedCapacity(command.UserId, now, cancellationToken), now)
            : account.Debit(reservation, now);
        if (debited)
        {
            await accounts.Save(account, cancellationToken);
        }

        return new DebitReservedCreditsResponse(reservation.Id, debited);
    }
}