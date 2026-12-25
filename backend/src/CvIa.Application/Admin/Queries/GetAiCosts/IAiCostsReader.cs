using CvIa.Domain.Admin;

namespace CvIa.Application.Admin.Queries.GetAiCosts;

public interface IAiCostsReader
{
    /// <summary>Les groupes et le total de la période ; le total est toujours rendu.</summary>
    Task<(IReadOnlyList<AiCostRow> Rows, AiCostRow Totals)> Calls(
        DateTimeOffset from, DateTimeOffset to, string groupBy, CancellationToken cancellationToken);

    Task<IReadOnlyList<Revenue>> ConfirmedRevenue(DateTimeOffset from, DateTimeOffset to, CancellationToken cancellationToken);
}