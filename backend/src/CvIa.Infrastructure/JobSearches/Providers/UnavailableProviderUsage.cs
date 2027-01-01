using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;

namespace CvIa.Infrastructure.JobSearches.Providers;

/// <summary>Aucun fournisseur branché : aucun budget à lire.</summary>
internal sealed class UnavailableProviderUsage : IProviderUsage
{
    public ProviderAllowance? Allowance => null;

    public Task<ProviderUsage?> Read(CancellationToken cancellationToken) => Task.FromResult<ProviderUsage?>(null);
}