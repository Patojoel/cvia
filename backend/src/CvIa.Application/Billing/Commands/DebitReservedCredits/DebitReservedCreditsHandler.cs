using CvIa.Application.Shared;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;

namespace CvIa.Application.Billing.Commands.DebitReservedCredits;

/// <summary>UC-025 R3, R6 : termine la réservation en débit ; réservation absente ou d'un autre compte : 404.</summary>
public sealed class DebitReservedCreditsHandler(ICreditAccountRepository accounts, TimeProvider clock)
    : ICommandHandler<DebitReservedCreditsCommand, DebitReservedCreditsResponse>
{
    public async Task<DebitReservedCreditsResponse> Handle(DebitReservedCreditsCommand command, CancellationToken cancellationToken)
    {
        var reservation = await accounts.FindReservation(command.UserId, command.ReservationId, cancellationToken) ?? throw new CreditReservationNotFound();
        var account = await accounts.Find(command.UserId, cancellationToken) ?? throw new CreditReservationNotFound();
        var debited = account.Debit(reservation, clock.GetUtcNow());
        if (debited)
        {
            await accounts.Save(account, cancellationToken);
        }

        return new DebitReservedCreditsResponse(reservation.Id, debited);
    }
}