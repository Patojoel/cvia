using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobCatalog.Persistence;

/// <summary>Une seule instruction par table, dans la transaction de la commande : des dizaines de milliers de lignes, sans suivi.</summary>
internal sealed class EfTradeRepository(CvIaDbContext db) : ITradeRepository
{
    public async Task Seed(
        IReadOnlyList<Trade> trades, IReadOnlyList<TradeName> names, DateTimeOffset at, CancellationToken cancellationToken)
    {
        string[] codes = [.. trades.Select(t => t.Code)];
        string[] french = [.. trades.Select(t => t.NameFr)];
        string[] english = [.. trades.Select(t => t.NameEn)];
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO trades (code, name_fr, name_en)
            SELECT t.code, t.name_fr, t.name_en FROM unnest({codes}, {french}, {english}) AS t(code, name_fr, name_en)
            ON CONFLICT (code) DO UPDATE SET name_fr = excluded.name_fr, name_en = excluded.name_en
            """, cancellationToken);

        string[] keys = [.. names.Select(n => n.Key)];
        string[] tradeCodes = [.. names.Select(n => n.TradeCode)];
        // Rien n'est effacé ni réécrit : un nom déjà là, appris par l'IA compris, garde son origine.
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO trade_names (name_key, trade_code, origin, created_at)
            SELECT n.name_key, n.trade_code, 'seed', {at} FROM unnest({keys}, {tradeCodes}) AS n(name_key, trade_code)
            ON CONFLICT (name_key, trade_code) DO NOTHING
            """, cancellationToken);
    }

    public async Task Learn(IReadOnlyList<TradeName> names, DateTimeOffset at, CancellationToken cancellationToken)
    {
        string[] keys = [.. names.Select(n => n.Key)];
        string[] codes = [.. names.Select(n => n.TradeCode)];
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO trade_names (name_key, trade_code, origin, created_at)
            SELECT n.name_key, n.trade_code, {TradeNameRecord.Ai}, {at} FROM unnest({keys}, {codes}) AS n(name_key, trade_code)
            ON CONFLICT (name_key, trade_code) DO NOTHING
            """, cancellationToken);
    }
}