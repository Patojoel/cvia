using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;

namespace CvIa.UnitTests.Fakes;

public sealed class FixedProviderUsage : IProviderUsage
{
    public ProviderAllowance? Allowance { get; set; } = ProviderAllowance.Of(5m, 0.15m);

    public Task<ProviderUsage?> Read(CancellationToken cancellationToken) => Task.FromResult<ProviderUsage?>(null);
}