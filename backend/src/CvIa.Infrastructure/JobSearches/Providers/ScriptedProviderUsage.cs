using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;

using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.JobSearches.Providers;

/// <summary>
/// Le budget de Development et Test : 5 $, rien de dépensé, renouvelé le mois suivant, sans réseau. Les tests le règlent. Jamais branché en
/// production.
/// </summary>
internal sealed class ScriptedProviderUsage(IOptions<ApifyOptions> options, TimeProvider clock) : IProviderUsage
{
    public bool IsConnected { get; set; } = true;

    /// <summary>Le fournisseur ne répond plus.</summary>
    public bool IsDown { get; set; }

    public decimal UsedUsd { get; set; }

    public DateTimeOffset? RenewsAt { get; set; }

    public ProviderAllowance? Allowance => IsConnected ? ApifyJobSearchProvider.AllowanceOf(options.Value) : null;

    public Task<ProviderUsage?> Read(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var nextMonth = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero).AddMonths(1);
        return Task.FromResult(IsDown ? null : new ProviderUsage(options.Value.MonthlyBudgetUsd, UsedUsd, RenewsAt ?? nextMonth));
    }
}