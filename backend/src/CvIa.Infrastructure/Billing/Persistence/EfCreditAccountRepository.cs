using CvIa.Domain.Billing;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Persistence;

/// <summary>
/// Les mouvements s'insèrent, jamais ne se modifient (UC-020 R6). Le solde s'insère avec le premier mouvement, puis change avec
/// la <c>version</c> lue comme valeur d'origine (verrou optimiste) ; <c>ck_credit_balances_available</c> refuse un solde négatif.
/// </summary>
internal sealed class EfCreditAccountRepository(CvIaDbContext db) : ICreditAccountRepository
{
    public async Task<CreditAccount?> Find(Guid userId, CancellationToken cancellationToken)
    {
        var record = await db.CreditBalances.SingleOrDefaultAsync(b => b.UserId == userId, cancellationToken);
        return record is null ? null : CreditAccount.Restore(record.UserId, record.Available, record.Version);
    }

    public Task Save(CreditAccount account, CancellationToken cancellationToken)
    {
        if (account.IsNew)
        {
            db.CreditBalances.Add(new CreditBalanceRecord { UserId = account.Id, Available = account.Available, Version = 0 });
        }
        else
        {
            var record = db.CreditBalances.Local.Single(b => b.UserId == account.Id);
            record.Available = account.Available;
            db.Entry(record).Property(b => b.Version).OriginalValue = account.Version;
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
        return Task.CompletedTask;
    }
}