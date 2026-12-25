using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.Infrastructure.JobSearches.Providers;

/// <summary>Aucun fournisseur branché : la recherche ne se propose pas.</summary>
internal sealed class UnavailableJobSearchProvider : IJobSearchProvider
{
    public int MonthlySearches => 0;

    public Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken) => throw new JobSearchUnavailable();
}