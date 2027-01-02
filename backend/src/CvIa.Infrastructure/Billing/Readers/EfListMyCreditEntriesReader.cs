using CvIa.Application.Billing.Queries.GetMyCredits;
using CvIa.Application.Billing.Queries.ListMyCreditEntries;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Billing.Readers;

/// <summary>Une table (LINQ <c>AsNoTracking</c>), filtrée par l'utilisateur du jeton (UC-021 R8).</summary>
internal sealed class EfListMyCreditEntriesReader(CvIaDbContext db) : IListMyCreditEntriesReader
{
    public async Task<MyCreditEntriesReadModel> Read(ListMyCreditEntriesQuery query, CancellationToken cancellationToken)
    {
        // UC-024 R3 : une échéance à 0 ne sert qu'à marquer le lot traité ; elle ne s'affiche pas.
        var mine = db.CreditEntries.AsNoTracking().Where(e => e.UserId == query.UserId && e.Amount != 0);
        var total = await mine.CountAsync(cancellationToken);
        var page = query.Page.Within(total);
        var entries = await mine
            .OrderByDescending(e => e.CreatedAt)
            .ThenByDescending(e => e.Id)
            .Skip(page.Skip)
            .Take(page.Size)
            .Select(e => new CreditEntryReadModel(e.Id, e.Kind, e.Amount, e.CreatedAt, e.ExpiresAt))
            .ToListAsync(cancellationToken);
        return new MyCreditEntriesReadModel(entries, page.Number, total);
    }
}