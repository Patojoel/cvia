using CvIa.Application.Shared;
using CvIa.Domain.Admin;

namespace CvIa.Application.Admin.Queries.GetAiCosts;

public sealed class GetAiCostsHandler(IAiCostsReader reader) : IQueryHandler<GetAiCostsQuery, AiCostsReadModel>
{
    public async Task<AiCostsReadModel> Handle(GetAiCostsQuery query, CancellationToken cancellationToken)
    {
        var (rows, totals) = await reader.Calls(query.From, query.To, query.GroupBy, cancellationToken);
        var revenue = await reader.ConfirmedRevenue(query.From, query.To, cancellationToken);
        return new AiCostsReadModel(
            rows, totals, [.. revenue.Select(r => new RevenueRow(r.Currency, r.AmountMinor, r.MinorPerUsd))],
            CostToRevenue.Ratio(totals.KnownCostUsdMicros, revenue));
    }
}