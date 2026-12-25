using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.JobSearches.Providers;

/// <summary>
/// UC-096 : les offres rassemblées par Google, lues par un outil d'Apify, en un seul appel. Il ne reçoit que le métier, la ville, le pays et
/// la langue (R12). Durée, coût et taille de la réponse sont bornés ; toute panne devient <see cref="JobSearchUnavailable"/>.
/// </summary>
internal sealed partial class ApifyJobSearchProvider(IHttpClientFactory clients, IOptions<ApifyOptions> options, ILogger<ApifyJobSearchProvider> logger)
    : IJobSearchProvider
{
    public const string ClientName = "apify";
    private const int MaxResponseBytes = 5 * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public int MonthlySearches => options.Value.MonthlySearches;

    public static void Configure(HttpClient client)
    {
        client.BaseAddress = new Uri("https://api.apify.com/v2/");
        client.MaxResponseContentBufferSize = MaxResponseBytes;
        // Le délai de chaque recherche est posé par Find.
        client.Timeout = Timeout.InfiniteTimeSpan;
    }

    public async Task<IReadOnlyList<FoundPosting>> Find(JobSearchQuery query, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        // Apify s'arrête de lui-même au délai ; la marge laisse arriver sa réponse.
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds + 15));
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, string.Create(
                CultureInfo.InvariantCulture,
                $"acts/{settings.Actor}/run-sync-get-dataset-items?timeout={settings.TimeoutSeconds}&maxItems={JobSearchRules.MaxOffers}&maxTotalChargeUsd={settings.MaxChargeUsd}"))
            {
                Content = JsonContent.Create(InputOf(query), options: Json),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.Token);
            using var response = await clients.CreateClient(ClientName).SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                LogFailure(logger, ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture));
                throw new JobSearchUnavailable();
            }

            var items = await response.Content.ReadFromJsonAsync<List<Item?>>(Json, timeout.Token) ?? [];
            return items.OfType<Item>().Select(ToPosting).ToList();
        }
        catch (Exception error) when (
            error is HttpRequestException or JsonException || (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogFailure(logger, error.GetType().Name);
            throw new JobSearchUnavailable();
        }
    }

    private static object InputOf(JobSearchQuery query)
    {
        var country = new RegionInfo(query.CountryCode).EnglishName;
        return new
        {
            Keyword = query.Job,
            Location = query.Town.Length > 0 ? $"{query.Town}, {country}" : country,
            MaxItems = JobSearchRules.MaxOffers,
            FetchDetails = true,
            Locale = new { query.CountryCode, LanguageCode = query.Language },
        };
    }

    private static FoundPosting ToPosting(Item item) => new(
        item.Title ?? "",
        item.Company ?? "",
        item.Location ?? "",
        item.Description?.Text ?? "",
        new[] { item.ApplyUrl, item.Source?.Url }.Concat((item.ApplyOptions ?? []).Select(option => option?.Url)).OfType<string>().ToList(),
        DateOf(item.Dates?.PostedAt),
        DateOf(item.Dates?.ValidThrough));

    private static DateOnly? DateOf(string? text) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date) ? DateOnly.FromDateTime(date.UtcDateTime) : null;

    private sealed record Item(
        string? Title,
        string? Company,
        string? Location,
        ItemText? Description,
        ItemDates? Dates,
        ItemSource? Source,
        string? ApplyUrl,
        IReadOnlyList<ItemLink?>? ApplyOptions);

    private sealed record ItemText(string? Text);

    private sealed record ItemDates(string? PostedAt, string? ValidThrough);

    private sealed record ItemSource(string? Url);

    private sealed record ItemLink(string? Url);

    // Ni le métier cherché, ni la réponse : seulement la nature de l'échec.
    [LoggerMessage(Level = LogLevel.Warning, Message = "Recherche d'offres en échec ({Reason})")]
    private static partial void LogFailure(ILogger logger, string reason);
}