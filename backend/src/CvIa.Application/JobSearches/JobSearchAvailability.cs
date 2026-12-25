using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;

namespace CvIa.Application.JobSearches;

/// <summary>UC-096 R13 : la recherche est ouverte s'il y a un fournisseur et s'il reste du budget sur les 30 derniers jours.</summary>
public sealed class JobSearchAvailability(IJobSearchProvider provider, IJobSearchRepository searches, TimeProvider clock)
{
    public async Task<bool> IsOpen(CancellationToken cancellationToken) =>
        provider.MonthlySearches > 0
        && await searches.CountAllSince(clock.GetUtcNow() - JobSearchRules.KeepFor, cancellationToken) < provider.MonthlySearches;
}