using CvIa.Domain.Billing;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Persistence;

/// <summary>
/// Les mouvements s'insèrent, jamais ne se modifient (UC-020 R6). Le solde s'insère avec le premier mouvement, puis change avec
/// la <c>version</c> lue comme valeur d'origine (verrou optimiste) ; <c>ck_credit_balances_available</c> refuse un solde négatif.
/// Une réservation et sa fin s'insèrent, une fois chacune (UC-025).
/// </summary>
internal sealed class EfCreditAccountRepository(CvIaDbContext db, OutboxWriter outbox) : ICreditAccountRepository
{
    public async Task<CreditAccount?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var record = await db.CreditBalances.SingleOrDefaultAsync(b => b.UserId == userId, cancellationToken);
        return record is null ? null : CreditAccount.Restore(record.UserId, record.Available, record.Version, record.Offered);
    }

    public async Task<CreditReservation?> FindReservation(Guid userId, Guid reservationId, CancellationToken cancellationToken)
    {
        var record = await db.CreditReservations.AsNoTracking()
            .SingleOrDefaultAsync(r => r.UserId == userId && r.Id == reservationId, cancellationToken);
        return record is null ? null : await Restore(record, cancellationToken);
    }

    public async Task<CreditReservation?> FindReservationFor(Guid userId, Guid sourceId, CancellationToken cancellationToken)
    {
        var record = await db.CreditReservations.AsNoTracking()
            .SingleOrDefaultAsync(r => r.UserId == userId && r.SourceId == sourceId, cancellationToken);
        return record is null ? null : await Restore(record, cancellationToken);
    }

    public async Task<CreditAdjustment?> FindAdjustment(Guid adminId, string idempotencyKey, CancellationToken cancellationToken)
    {
        var record = await db.CreditAdjustments.AsNoTracking()
            .SingleOrDefaultAsync(a => a.AdminId == adminId && a.IdempotencyKey == idempotencyKey, cancellationToken);
        if (record is null)
        {
            return null;
        }

        var amount = await db.CreditEntries.AsNoTracking()
            .Where(e => e.UserId == record.UserId && e.Id == record.EntryId)
            .Select(e => e.Amount)
            .SingleAsync(cancellationToken);
        return new CreditAdjustment(
            record.EntryId, record.UserId, record.AdminId, CreditAdjustmentReasons.Parse(record.Reason), amount, record.IdempotencyKey);
    }

    public async Task<int> CreditsFrom(Guid userId, CreditEntryKind kind, Guid sourceId, CancellationToken cancellationToken)
    {
        var code = BillingCodes.Kind(kind);
        return await db.CreditEntries.AsNoTracking()
            .Where(e => e.UserId == userId && e.Kind == code && e.SourceId == sourceId)
            .SumAsync(e => e.Amount, cancellationToken);
    }

    // Le plafond d'un admin porte sur tous les comptes qu'il a corrigés : filtré par lui, pas par un compte.
    public async Task<int> AddedBy(Guid adminId, DateTimeOffset since, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<int>($"""
            SELECT coalesce(sum(e.amount), 0)::int AS "Value"
            FROM credit_adjustments a
            JOIN credit_entries e ON e.id = a.entry_id AND e.user_id = a.user_id
            WHERE a.admin_id = {adminId} AND e.amount > 0 AND e.created_at >= {since}
            """).ToListAsync(cancellationToken))[0];

    public async Task<IReadOnlyList<CreditEntry>> OpenOfferedLots(Guid userId, CancellationToken cancellationToken)
    {
        var lots = await db.CreditEntries.AsNoTracking()
            .Where(e => e.UserId == userId && e.ExpiresAt != null && e.Amount > 0)
            .Where(lot => !db.CreditEntries.Any(e => e.UserId == userId && e.Kind == BillingCodes.Expiry && e.SourceId == lot.Id))
            .OrderBy(lot => lot.ExpiresAt)
            .ThenBy(lot => lot.Id)
            .ToListAsync(cancellationToken);
        return lots
            .Select(lot => new CreditEntry(lot.Id, lot.UserId, BillingCodes.Kind(lot.Kind), lot.Amount, lot.CreatedAt, lot.ExpiresAt, lot.SourceId))
            .ToList();
    }

    public Task Save(CreditAccount account, CancellationToken cancellationToken)
    {
        if (account.IsNew)
        {
            db.CreditBalances.Add(new CreditBalanceRecord { UserId = account.Id, Available = account.Available, Offered = account.Offered, Version = 0 });
        }
        else
        {
            var record = db.CreditBalances.Local.Single(b => b.UserId == account.Id);
            record.Available = account.Available;
            record.Offered = account.Offered;
            // Deux débits dans la même transaction (UC-062 R2 : CV et lettre) : le compte relu porte déjà la version d'avance ; la
            // valeur d'origine reste celle lue en base, sinon le verrou optimiste refuserait le second.
            var version = db.Entry(record).Property(b => b.Version);
            if (!version.IsModified)
            {
                version.OriginalValue = account.Version;
            }

            record.Version = account.Version + 1;
        }

        db.CreditEntries.AddRange(account.NewEntries.Select(entry => new CreditEntryRecord
        {
            Id = entry.Id,
            UserId = entry.UserId,
            Kind = BillingCodes.Kind(entry.Kind),
            Amount = entry.Amount,
            SourceId = entry.SourceId,
            ExpiresAt = entry.ExpiresAt,
            CreatedAt = entry.CreatedAt,
        }));
        db.CreditReservations.AddRange(account.NewReservations.Select(reservation => new CreditReservationRecord
        {
            Id = reservation.Id,
            UserId = reservation.UserId,
            SourceId = reservation.SourceId,
            Credits = reservation.Credits,
            OfferedCredits = reservation.OfferedCredits,
            ReservedAt = reservation.ReservedAt,
        }));
        db.CreditReservationCompletedSteps.AddRange(account.CompletedReservations
            .Where(reservation => reservation.Completion is not null)
            .Select(reservation => new CreditReservationCompletedStepRecord
            {
                ReservationId = reservation.Id,
                UserId = reservation.UserId,
                Outcome = BillingCodes.Outcome(reservation.Completion!.Outcome),
                CompletedAt = reservation.Completion.CompletedAt,
            }));
        db.CreditAdjustments.AddRange(account.NewAdjustments.Select(adjustment => new CreditAdjustmentRecord
        {
            EntryId = adjustment.EntryId,
            UserId = adjustment.UserId,
            AdminId = adjustment.AdminId,
            Reason = CreditAdjustmentReasons.Code(adjustment.Reason),
            IdempotencyKey = adjustment.IdempotencyKey,
        }));
        outbox.Add(account.PullEvents());
        return Task.CompletedTask;
    }

    private async Task<CreditReservation> Restore(CreditReservationRecord record, CancellationToken cancellationToken)
    {
        var step = await db.CreditReservationCompletedSteps.AsNoTracking()
            .SingleOrDefaultAsync(s => s.UserId == record.UserId && s.ReservationId == record.Id, cancellationToken);
        var completion = step is null
            ? null
            : new CreditReservationCompletion(
                step.Outcome == BillingCodes.Debited ? CreditReservationOutcome.Debited : CreditReservationOutcome.Refunded,
                step.CompletedAt);
        return new CreditReservation(record.Id, record.UserId, record.SourceId, record.Credits, record.OfferedCredits, record.ReservedAt, completion);
    }
}