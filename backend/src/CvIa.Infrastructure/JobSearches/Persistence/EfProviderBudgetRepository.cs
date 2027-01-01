using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobSearches.Persistence;

internal sealed class EfProviderBudgetRepository(CvIaDbContext db) : IProviderBudgetRepository
{
    public async Task<ProviderBudget?> Find(string provider, CancellationToken cancellationToken) =>
        ToBudget(await db.ProviderBudgets.AsNoTracking().SingleOrDefaultAsync(b => b.Provider == provider, cancellationToken));

    public async Task<ProviderBudget?> Lock(string provider, CancellationToken cancellationToken) =>
        ToBudget((await BoundedLock.Take(
            db,
            () => db.ProviderBudgets
                .FromSql($"""
                    SELECT provider, limit_usd_micros, used_usd_micros, renews_at, read_at
                    FROM provider_budgets
                    WHERE provider = {provider}
                    FOR UPDATE
                    """)
                .AsNoTracking()
                .ToListAsync(cancellationToken),
            cancellationToken)).SingleOrDefault());

    // Un compte de recherches, tous comptes : aucun filtre user_id, rien n'en sort vers un client.
    public async Task<int> CountSearchesSince(DateTimeOffset since, DateTimeOffset pendingSince, CancellationToken cancellationToken) =>
        (await db.Database.SqlQuery<int>($"""
            SELECT count(*)::int AS "Value"
            FROM job_search_tasks t
            LEFT JOIN ai_job_completed_steps f ON f.job_id = t.job_id
            WHERE t.purpose IN ({JobSearchPurposes.Elsewhere}, {JobSearchPurposes.Complete})
              AND (t.requested_at >= {since}
                   OR f.completed_at >= {since}
                   OR (f.job_id IS NULL AND t.requested_at >= {pendingSince}))
            """).ToListAsync(cancellationToken))[0];

    public async Task Save(ProviderBudget budget, CancellationToken cancellationToken)
    {
        var record = await db.ProviderBudgets.SingleOrDefaultAsync(b => b.Provider == budget.Provider, cancellationToken);
        if (record is null)
        {
            record = new ProviderBudgetRecord { Provider = budget.Provider };
            db.ProviderBudgets.Add(record);
        }

        record.LimitUsdMicros = budget.LimitUsdMicros;
        record.UsedUsdMicros = budget.UsedUsdMicros;
        record.RenewsAt = budget.RenewsAt.ToUniversalTime();
        record.ReadAt = budget.ReadAt.ToUniversalTime();
    }

    private static ProviderBudget? ToBudget(ProviderBudgetRecord? record) => record is null
        ? null
        : new ProviderBudget(record.Provider, record.LimitUsdMicros, record.UsedUsdMicros, record.RenewsAt, record.ReadAt);
}