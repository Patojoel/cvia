using CvIa.Application.Shared;
using CvIa.Domain.Admin;

namespace CvIa.Application.Admin.Queries.GetBetaMetrics;

public sealed class GetBetaMetricsHandler(IBetaMetricsReader reader) : IQueryHandler<GetBetaMetricsQuery, BetaMetricsReadModel>
{
    public async Task<BetaMetricsReadModel> Handle(GetBetaMetricsQuery query, CancellationToken cancellationToken)
    {
        var counts = await reader.Counts(query, cancellationToken);
        var (cost, revenue) = await reader.Money(query, cancellationToken);
        return new BetaMetricsReadModel([.. BetaMetrics.From(counts, cost, revenue, query.To - query.From)
            .Select(m => new BetaMetricRow(m.Code, m.Numerator, m.Denominator, m.Value, m.Target, m.IsMeasured))]);
    }
}