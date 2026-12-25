using CvIa.Application.Admin.Queries.GetAiCosts;

namespace CvIa.Api.Admin.Mappers;

internal static class AiCostsMapper
{
    private static readonly HashSet<string> Groupings = new(StringComparer.Ordinal) { "action", "model", "prompt_version", "country", "language" };

    /// <summary><c>null</c> pour une période ou un regroupement non permis.</summary>
    public static GetAiCostsQuery? ToQuery(DateTimeOffset? from, DateTimeOffset? to, string? groupBy) =>
        AdminPeriod.Read(from, to) is { } period && groupBy is not null && Groupings.Contains(groupBy)
            ? new GetAiCostsQuery(period.From, period.To, groupBy)
            : null;
}