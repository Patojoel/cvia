using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.JobCatalog.Persistence;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Readers;

/// <summary>Une liste publique, sans propriétaire : aucun filtre <c>user_id</c>.</summary>
internal sealed class EfTradeNamesReader(CvIaDbContext db) : ITradeNames
{
    public async Task<IReadOnlyDictionary<string, KnownTradeName>> Find(
        IReadOnlyCollection<string> keys, CancellationToken cancellationToken)
    {
        var rows = await db.TradeNames.AsNoTracking()
            .Where(n => keys.Contains(n.NameKey))
            .Select(n => new { n.NameKey, n.TradeCode, IsLearnt = n.Origin == TradeNameRecord.Ai })
            .ToListAsync(cancellationToken);

        return rows.GroupBy(row => row.NameKey, StringComparer.Ordinal).ToDictionary(
            same => same.Key,
            // Les données de départ l'emportent sur ce que l'IA avait rangé avant elles.
            same => same.Any(row => !row.IsLearnt)
                ? new KnownTradeName([.. same.Where(row => !row.IsLearnt).Select(row => row.TradeCode)])
                : new KnownTradeName([.. same.Select(row => row.TradeCode)], IsLearnt: true),
            StringComparer.Ordinal);
    }
}