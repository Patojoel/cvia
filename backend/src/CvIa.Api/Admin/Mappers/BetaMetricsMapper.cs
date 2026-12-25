using CvIa.Application.Admin.Queries.GetBetaMetrics;

namespace CvIa.Api.Admin.Mappers;

internal static class BetaMetricsMapper
{
    /// <summary><c>null</c> pour une période ou un filtre non permis.</summary>
    public static GetBetaMetricsQuery? ToQuery(DateTimeOffset? from, DateTimeOffset? to, string? countryCode, string? language) =>
        AdminPeriod.Read(from, to) is { } period
        && (countryCode is null || (countryCode.Length == 2 && countryCode.All(char.IsAsciiLetterUpper)))
        && language is null or "fr" or "en"
            ? new GetBetaMetricsQuery(period.From, period.To, countryCode, language)
            : null;
}