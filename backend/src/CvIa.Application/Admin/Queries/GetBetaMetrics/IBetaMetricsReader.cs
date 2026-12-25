using CvIa.Domain.Admin;

namespace CvIa.Application.Admin.Queries.GetBetaMetrics;

public interface IBetaMetricsReader
{
    Task<BetaCounts> Counts(GetBetaMetricsQuery filter, CancellationToken cancellationToken);

    /// <summary>Le coût est <c>null</c> si un appel abouti n'a pas de coût connu (UC-082 R7).</summary>
    Task<(long? AiCostUsdMicros, IReadOnlyList<Revenue> Revenue)> Money(GetBetaMetricsQuery filter, CancellationToken cancellationToken);
}