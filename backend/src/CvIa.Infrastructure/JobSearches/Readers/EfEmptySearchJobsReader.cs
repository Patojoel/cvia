using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.JobSearches.Readers;

/// <summary>La nuit lit les métiers de tous les comptes, sans savoir lesquels : aucun filtre <c>user_id</c>.</summary>
internal sealed class EfEmptySearchJobsReader(CvIaDbContext db) : IEmptySearchJobs
{
    private const int CountedDays = 30;

    public async Task<IReadOnlyList<string>> Since(DateOnly day, int take, CancellationToken cancellationToken) =>
        await db.EmptySearches.AsNoTracking()
            .Where(s => s.SearchedOn >= day.AddDays(-CountedDays))
            .GroupBy(s => s.Job)
            .Where(same => same.Max(s => s.SearchedOn) >= day
                && same.Select(s => s.UserId).Distinct().Count() >= EmptySearch.AccountsToLearn)
            .OrderByDescending(same => same.Select(s => s.UserId).Distinct().Count())
            .ThenBy(same => same.Key)
            .Select(same => same.Key)
            .Take(take)
            .ToListAsync(cancellationToken);
}