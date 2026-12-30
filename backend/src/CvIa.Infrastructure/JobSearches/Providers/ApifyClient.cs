using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using CvIa.Domain.JobSearches.Errors;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.JobSearches.Providers;

/// <summary>
/// Lance un outil d'Apify et lit sa réponse, en un seul appel. Durée, coût, taille et nombre d'outils à la fois sont bornés ; toute panne
/// devient <see cref="JobSearchUnavailable"/>.
/// </summary>
internal sealed partial class ApifyClient(IHttpClientFactory clients, IOptions<ApifyOptions> options, ILogger<ApifyClient> logger) : IDisposable
{
    public const string Name = "apify";
    private const int MaxResponseBytes = 5 * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly SemaphoreSlim _turns = new(options.Value.MaxParallelRuns);

    public static void Configure(HttpClient client)
    {
        client.BaseAddress = new Uri("https://api.apify.com/v2/");
        client.MaxResponseContentBufferSize = MaxResponseBytes;
        // Le délai de chaque outil est posé par Run.
        client.Timeout = Timeout.InfiniteTimeSpan;
    }

    public void Dispose() => _turns.Dispose();

    /// <summary><paramref name="input"/> : l'entrée de l'outil <paramref name="actor"/>. Un élément vide de la réponse est ignoré.</summary>
    public async Task<IReadOnlyList<TItem>> Run<TItem>(string actor, object input, int maxItems, CancellationToken cancellationToken)
        where TItem : class
    {
        await _turns.WaitAsync(cancellationToken);
        try
        {
            return await RunNow<TItem>(actor, input, maxItems, cancellationToken);
        }
        finally
        {
            _turns.Release();
        }
    }

    private async Task<IReadOnlyList<TItem>> RunNow<TItem>(string actor, object input, int maxItems, CancellationToken cancellationToken)
        where TItem : class
    {
        var settings = options.Value;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        // Apify s'arrête de lui-même au délai ; la marge laisse arriver sa réponse.
        timeout.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds + 15));
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, string.Create(
                CultureInfo.InvariantCulture,
                $"acts/{actor}/run-sync-get-dataset-items?timeout={settings.TimeoutSeconds}&maxItems={maxItems}&maxTotalChargeUsd={settings.MaxChargeUsd}"))
            {
                Content = JsonContent.Create(input, options: Json),
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.Token);
            using var response = await clients.CreateClient(Name).SendAsync(request, timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                LogFailure(logger, actor, ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture));
                throw new JobSearchUnavailable();
            }

            return (await response.Content.ReadFromJsonAsync<List<TItem?>>(Json, timeout.Token) ?? []).OfType<TItem>().ToList();
        }
        catch (Exception error) when (
            error is HttpRequestException or JsonException || (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogFailure(logger, actor, error.GetType().Name);
            throw new JobSearchUnavailable();
        }
    }

    // Ni le métier cherché, ni la réponse : seulement l'outil et la nature de l'échec.
    [LoggerMessage(Level = LogLevel.Warning, Message = "Recherche d'offres : {Actor} en échec ({Reason})")]
    private static partial void LogFailure(ILogger logger, string actor, string reason);
}