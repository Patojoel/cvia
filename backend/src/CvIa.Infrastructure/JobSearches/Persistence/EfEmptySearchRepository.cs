using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobSearches.Persistence;

internal sealed class EfEmptySearchRepository(CvIaDbContext db) : IEmptySearchRepository
{
    public async Task Record(Guid id, Guid userId, EmptySearch search, DateOnly day, CancellationToken cancellationToken)
    {
        // Les comptes à zéro d'un compte passent un à un : sinon la limite du jour se dépasserait.
        var account = $"empty-search:{userId}";
        await BoundedLock.Take(
            db,
            () => db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock(hashtextextended({account}, 0))", cancellationToken),
            cancellationToken);
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO empty_searches (id, user_id, country_code, job, town, searched_on)
            SELECT {id}, {userId}, {search.CountryCode}, {search.Job}, {search.Town}, {day}
            WHERE (SELECT count(*) FROM empty_searches WHERE user_id = {userId} AND searched_on = {day}) < {EmptySearch.MaxPerDay}
            ON CONFLICT (user_id, country_code, job, town, searched_on) DO NOTHING
            """, cancellationToken);
    }
}