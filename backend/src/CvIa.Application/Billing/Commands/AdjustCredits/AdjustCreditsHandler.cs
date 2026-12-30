using CvIa.Application.Identity.Queries.GetAccountAccess;
using CvIa.Application.Shared;
using CvIa.Domain.Billing;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;
using CvIa.Domain.Identity.Errors;

namespace CvIa.Application.Billing.Commands.AdjustCredits;

public sealed class AdjustCreditsHandler(
    IQueryDispatcher queries,
    ICreditAccountRepository accounts,
    IPaymentRepository payments,
    IIdGenerator ids,
    TimeProvider clock) : ICommandHandler<AdjustCreditsCommand, AdjustCreditsResponse>
{
    public async Task<AdjustCreditsResponse> Handle(AdjustCreditsCommand command, CancellationToken cancellationToken)
    {
        var replayed = await accounts.FindAdjustment(command.AdminId, command.IdempotencyKey, cancellationToken);
        if (replayed is not null)
        {
            if (replayed.UserId != command.AccountId || replayed.Amount != command.Amount || replayed.Reason != command.Reason)
            {
                throw new IdempotencyKeyReused();
            }

            var current = await accounts.Find(command.AccountId, cancellationToken) ?? throw new AccountNotFound();
            return new AdjustCreditsResponse(replayed.EntryId, current.Available, current.Offered);
        }

        var access = await queries.Send(new GetAccountAccessQuery(command.AccountId), cancellationToken);
        if (!access.Exists)
        {
            throw new AccountNotFound();
        }

        var now = clock.GetUtcNow();
        if (command.Amount > 0
            && await accounts.AddedBy(command.AdminId, now.AddDays(-1), cancellationToken) + command.Amount > CreditAccount.MaxAddedPerDay)
        {
            throw new CreditAdjustmentDailyLimit();
        }

        // Le compte se lit avant sa cause : un paiement confirmé entre les deux change la version, et l'écriture est refusée.
        var account = await accounts.Find(command.AccountId, cancellationToken) ?? CreditAccount.Open(command.AccountId);
        var source = command.SourceId is { } sourceId ? await Repaired(command, sourceId, cancellationToken) : null;
        var entryId = ids.NewId();
        account.Adjust(
            entryId, command.Amount, command.Reason, command.Comment.Trim(), command.AdminId, command.IdempotencyKey, source, access.IsBeingDeleted, now);
        await accounts.Save(account, cancellationToken);
        return new AdjustCreditsResponse(entryId, account.Available, account.Offered);
    }

    /// <summary>
    /// R9 : ce qu'une tâche débitée a vraiment coûté (UC-112 R2 : une recherche rend déjà ce qu'elle n'a pas trouvé ; une tâche en cours ou
    /// rendue se règle seule), ou un paiement dont les crédits ne sont pas arrivés.
    /// </summary>
    private async Task<CreditAdjustmentSource> Repaired(AdjustCreditsCommand command, Guid sourceId, CancellationToken cancellationToken)
    {
        int? credits = command.Reason switch
        {
            CreditAdjustmentReason.TaskRefund =>
                await accounts.FindReservationFor(command.AccountId, sourceId, cancellationToken) is
                { Completion.Outcome: CreditReservationOutcome.Debited } reservation
                    ? reservation.Credits - await accounts.CreditsFrom(command.AccountId, CreditEntryKind.Refund, reservation.Id, cancellationToken)
                    : null,
            CreditAdjustmentReason.UncreditedPayment =>
                await accounts.CreditsFrom(command.AccountId, CreditEntryKind.Purchase, sourceId, cancellationToken) == 0
                    ? await payments.CreditsOf(command.AccountId, sourceId, cancellationToken)
                    : null,
            _ => null,
        };
        return credits is { } inPlay ? new CreditAdjustmentSource(sourceId, inPlay) : throw new CreditAdjustmentSourceInvalid();
    }
}