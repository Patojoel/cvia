using CvIa.Application.Billing.Queries.GetMyCredits;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Readers;

/// <summary>Deux lectures d'une table chacune (LINQ <c>AsNoTracking</c>), toutes deux filtrées par l'utilisateur du jeton (UC-021 R8).</summary>
internal sealed class EfMyCreditsReader(CvIaDbContext db) : IMyCreditsReader
{
    public async Task<MyCreditsReadModel> Read(Guid userId, int maxEntries, CancellationToken cancellationToken)
    {
        var balance = await db.CreditBalances.AsNoTracking()
            .Where(b => b.UserId == userId)
            .Select(b => b.Available)
            .SingleOrDefaultAsync(cancellationToken);
        var entries = await db.CreditEntries.AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.CreatedAt)
            .ThenByDescending(e => e.Id)
            .Take(maxEntries)
            .Select(e => new CreditEntryReadModel(e.Id, e.Kind, e.Amount, e.CreatedAt, e.ExpiresAt))
            .ToListAsync(cancellationToken);
        return new MyCreditsReadModel(balance, entries);
    }
}