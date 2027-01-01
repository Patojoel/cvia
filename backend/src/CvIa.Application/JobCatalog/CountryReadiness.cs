using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.JobCatalog;

namespace CvIa.Application.JobCatalog;

/// <summary>UC-119 R12 : le pays devient prêt, ou ne l'est plus. Appelé la nuit, et quand une source est écartée.</summary>
public sealed class CountryReadiness(
    IPreparedCountryRepository countries, ICatalogUpkeep upkeep, JobCatalogLimits limits, TimeProvider clock)
{
    public async Task<bool> Assess(string countryCode, DateOnly today, Guid? exceptSourceId, CancellationToken cancellationToken)
    {
        if (await countries.Find(countryCode, cancellationToken) is not { } country)
        {
            return false;
        }

        var (sources, postings) = await upkeep.Figures(countryCode, today, exceptSourceId, cancellationToken);
        var isChanged = country.Assess(sources, postings, limits.MinActiveSources, limits.MinOpenPostings, clock.GetUtcNow());
        if (isChanged)
        {
            await countries.Save(country, cancellationToken);
        }

        return isChanged;
    }
}