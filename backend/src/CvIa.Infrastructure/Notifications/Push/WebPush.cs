using System.Net;

using CvIa.Application.Notifications.Ports;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CvIa.Infrastructure.Notifications.Push;

/// <summary>
/// Notifications d'un navigateur (Web Push, RFC 8030), signées par VAPID (RFC 8292) et sans contenu : le service du navigateur ne voit rien du
/// candidat. L'adresse n'est jamais journalisée.
/// </summary>
internal sealed partial class WebPush(IHttpClientFactory clients, IOptions<PushOptions> options, TimeProvider clock, ILogger<WebPush> logger)
    : INoticePush, IDisposable
{
    public const string ClientName = "web-push";

    /// <summary>Un téléphone éteint reçoit la notification s'il revient dans les 12 heures.</summary>
    private const string TimeToLive = "43200";

    private readonly Lazy<ECDsaSecurityKey> _key = new(() => new ECDsaSecurityKey(options.Value.CreateKey()));

    public string? PublicKey => options.Value.IsConfigured ? options.Value.PublicKey : null;

    public static void Configure(HttpClient client) => client.Timeout = TimeSpan.FromSeconds(5);

    public async Task<PushDelivery> Send(string endpoint, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint) { Content = new ByteArrayContent([]) };
        request.Headers.TryAddWithoutValidation("Authorization", $"vapid t={TokenFor(new Uri(endpoint))}, k={PublicKey}");
        request.Headers.Add("TTL", TimeToLive);
        try
        {
            using var client = clients.CreateClient(ClientName);
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return PushDelivery.Sent;
            }

            LogRefused(logger, (int)response.StatusCode);
            return response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone ? PushDelivery.Gone : PushDelivery.Failed;
        }
        catch (Exception error) when (error is HttpRequestException || (error is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            LogUnreachable(logger, error.GetType().Name);
            return PushDelivery.Failed;
        }
    }

    public void Dispose()
    {
        if (_key.IsValueCreated)
        {
            _key.Value.ECDsa.Dispose();
        }
    }

    private string TokenFor(Uri endpoint)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(new SecurityTokenDescriptor
        {
            Audience = endpoint.GetLeftPart(UriPartial.Authority),
            Expires = now.AddHours(12),
            Claims = new Dictionary<string, object> { ["sub"] = options.Value.Subject! },
            SigningCredentials = new SigningCredentials(_key.Value, SecurityAlgorithms.EcdsaSha256),
        });
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notification refusée par le service du navigateur ({StatusCode})")]
    private static partial void LogRefused(ILogger logger, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Service de notifications injoignable ({ErrorType})")]
    private static partial void LogUnreachable(ILogger logger, string errorType);
}