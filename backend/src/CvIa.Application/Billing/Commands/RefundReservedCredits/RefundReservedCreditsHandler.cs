using CvIa.Application.Shared;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;

namespace CvIa.Application.Billing.Commands.RefundReservedCredits;

/// <summary>
/// UC-025 R4, R5, R6 : rend les crédits ; la part offerte redevient offerte tant que des lots offerts sont encore valides, sinon elle expire.
/// </summary>
public sealed class RefundReservedCreditsHandler(ICreditAccountRepository accounts, IIdGenerator ids, TimeProvider clock)
    : ICommandHandler<RefundReservedCreditsCommand, RefundReservedCreditsResponse>
{
    public async Task<RefundReservedCreditsResponse> Handle(RefundReservedCreditsCommand command, CancellationToken cancellationToken)
    {
        var reservation = await accounts.FindReservation(command.UserId, command.ReservationId, cancellationToken) ?? throw new CreditReservationNotFound();
        var account = await accounts.Find(command.UserId, cancellationToken) ?? throw new CreditReservationNotFound();
        var now = clock.GetUtcNow();
        var lots = await accounts.OpenOfferedLots(command.UserId, cancellationToken);
        var offeredCapacity = lots.Where(lot => lot.ExpiresAt > now).Sum(lot => lot.Amount);

        var refunded = account.Refund(reservation, ids.NewId(), ids.NewId(), offeredCapacity, now);
        if (refunded)
        {
            await accounts.Save(account, cancellationToken);
        }

        return new RefundReservedCreditsResponse(reservation.Id, refunded, account.Available);
    }
}