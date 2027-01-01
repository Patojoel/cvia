using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.JobSearches.Providers;

/// <summary>UC-121 R10 : la limite du mois, la dépense et le renouvellement qu'Apify annonce (<c>users/me/limits</c>, gratuit).</summary>
internal sealed partial class ApifyProviderUsage(IHttpClientFactory clients, IOptions<ApifyOptions> options, ILogger<ApifyProviderUsage> logger)
    : IProviderUsage
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    public ProviderAllowance? Allowance => ApifyJobSearchProvider.AllowanceOf(options.Value);

    public async Task<ProviderUsage?> Read(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "users/me/limits");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.Token);
            using var response = await clients.CreateClient(ApifyClient.Name).SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                LogFailure(logger, ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture));
                return null;
            }

            var answer = await response.Content.ReadFromJsonAsync<Answer>(JsonSerializerOptions.Web, timeout.Token);
            if (answer?.Data is
                {
                    MonthlyUsageCycle.EndAt: { } endAt,
                    Limits.MaxMonthlyUsageUsd: >= 0 and var limit,
                    Current.MonthlyUsageUsd: >= 0 and var used,
                }
                && endAt < DateTimeOffset.MaxValue.AddDays(-1))
            {
                // Apify donne le dernier instant du mois, à la milliseconde : le mois suivant commence juste après.
                return new ProviderUsage(limit, used, endAt.AddMilliseconds(1).ToUniversalTime());
            }

            LogFailure(logger, "réponse incomplète");
            return null;
        }
        catch (Exception error) when (
            error is HttpRequestException or JsonException || (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogFailure(logger, error.GetType().Name);
            return null;
        }
    }

    // Ni le jeton, ni la réponse : seulement la nature de l'échec.
    [LoggerMessage(Level = LogLevel.Warning, Message = "Budget de recherche : lecture d'Apify en échec ({Reason})")]
    private static partial void LogFailure(ILogger logger, string reason);

    private sealed record Answer(Month? Data);

    private sealed record Month(Cycle? MonthlyUsageCycle, Maximums? Limits, Spent? Current);

    private sealed record Cycle(DateTimeOffset? EndAt);

    private sealed record Maximums(decimal? MaxMonthlyUsageUsd);

    private sealed record Spent(decimal? MonthlyUsageUsd);
}