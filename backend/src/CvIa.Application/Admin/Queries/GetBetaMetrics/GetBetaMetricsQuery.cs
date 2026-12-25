using CvIa.Application.Shared;

namespace CvIa.Application.Admin.Queries.GetBetaMetrics;

/// <summary>UC-085 : les indicateurs d'une période, pour un pays et une langue de l'interface, ou tous.</summary>
public sealed record GetBetaMetricsQuery(DateTimeOffset From, DateTimeOffset To, string? CountryCode, string? Language)
    : IQuery<BetaMetricsReadModel>;