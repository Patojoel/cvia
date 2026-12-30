using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Domain.Identity;
using CvIa.Domain.Identity.Errors;
using CvIa.Infrastructure.Identity.Options;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Identity.Providers;

/// <summary>
/// UC-111 : l'API WhatsApp officielle (Meta Cloud API), avec un modèle « authentification ». Aucun nouvel essai : deux messages, deux
/// factures. <see cref="OtpDeliveryFailed"/> ne part que si le message n'est certainement pas parti : erreur de Meta, redirection, refus
/// 4xx ou connexion jamais établie. Dans le doute (délai, coupure, toute réponse 5xx, succès sans identifiant), l'envoi rend la main : le
/// code reste valable et compté. Les journaux ne portent que le code HTTP, le code d'erreur numérique de Meta ou la nature de l'échec : jamais de
/// numéro, de code, de jeton ni de corps.
/// </summary>
internal sealed partial class WhatsAppOtpSender(
    IHttpClientFactory clients, IOptions<OtpOptions> options, ILogger<WhatsAppOtpSender> logger) : IOtpSender
{
    public const string ClientName = "whatsapp";

    private const int MaxResponseBytes = 64 * 1024;

    /// <summary>Hôte fixe : le jeton ne part nulle part ailleurs, quelle que soit la configuration.</summary>
    private static readonly Uri GraphApi = new("https://graph.facebook.com/");

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    public static void AddClient(IServiceCollection services) =>
        services.AddHttpClient(ClientName, client =>
            {
                client.BaseAddress = GraphApi;
                client.Timeout = Timeout;
                client.MaxResponseContentBufferSize = MaxResponseBytes;
            })
            // Les journaux par défaut d'HttpClient sortiraient l'adresse et, en Trace, les en-têtes.
            .RemoveAllLoggers()
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });

    public async Task Send(OtpMessage message, CancellationToken cancellationToken)
    {
        // Jamais détourné en silence : l'utilisateur attendrait un SMS qui ne viendra pas.
        if (message.Channel != OtpChannel.WhatsApp)
        {
            throw new OtpChannelUnavailable();
        }

        // Une demande déjà abandonnée ne part pas. Ensuite, seul le délai de 5 secondes arrête l'envoi : un client qui raccroche
        // annulerait sinon l'écriture d'un message déjà facturé, hors de tout plafond.
        cancellationToken.ThrowIfCancellationRequested();

        using var request = Request(message, options.Value.WhatsApp);
        try
        {
            using var response = await clients.CreateClient(ClientName).SendAsync(request, CancellationToken.None);
            var body = await response.Content.ReadAsByteArrayAsync(CancellationToken.None);
            var status = (int)response.StatusCode;

            // Une panne de Meta ne dit pas si le message est parti, même avec un objet « error ».
            if (status >= 500)
            {
                LogDoubtfulAnswer(logger, status);
                return;
            }

            // Sinon un objet « error » est un refus, quel que soit le statut.
            if (!HasError(body))
            {
                if (response.IsSuccessStatusCode && HasMessageId(body))
                {
                    return;
                }

                if (status is < 300 or (int)HttpStatusCode.RequestTimeout)
                {
                    LogDoubtfulAnswer(logger, status);
                    return;
                }
            }

            LogRefusal(status, MetaCodeIn(body));
        }
        catch (HttpRequestException error) when (NeverConnected(error))
        {
            LogFailed(logger, error.HttpRequestError.ToString());
        }
        catch (Exception error)
        {
            // La demande est peut-être arrivée. Le type seul : un message d'exception peut la citer.
            LogDoubtfulFailure(logger, error.GetType().Name);
            return;
        }

        throw new OtpDeliveryFailed();
    }

    private static HttpRequestMessage Request(OtpMessage message, WhatsAppOtpOptions settings)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"{settings.ApiVersion}/{settings.PhoneNumberId}/messages")
        {
            Content = JsonContent.Create(Template(message, settings), options: Json),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", settings.AccessToken);
        return request;
    }

    private static bool NeverConnected(HttpRequestException error) => error.HttpRequestError is
        HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError
        or HttpRequestError.SecureConnectionError or HttpRequestError.ProxyTunnelError;

    private static object Template(OtpMessage message, WhatsAppOtpOptions settings)
    {
        object[] code = [new { Type = "text", Text = message.Code }];
        return new
        {
            MessagingProduct = "whatsapp",
            RecipientType = "individual",
            To = message.Phone.Value.TrimStart('+'),
            Type = "template",
            Template = new
            {
                Name = settings.TemplateName,
                Language = new { Code = message.Language == UiLanguage.En ? settings.LanguageEn : settings.LanguageFr },
                Components = new object[]
                {
                    new { Type = "body", Parameters = code },
                    // Le bouton « copier le code » du modèle d'authentification.
                    new { Type = "button", SubType = "url", Index = "0", Parameters = code },
                },
            },
        };
    }

    private static bool HasError(byte[] body) => Read(body, root =>
        root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object);

    private static bool HasMessageId(byte[] body) => Read(body, root =>
        root.TryGetProperty("messages", out var messages)
        && messages.ValueKind == JsonValueKind.Array
        && messages.GetArrayLength() > 0
        && messages[0].ValueKind == JsonValueKind.Object
        && messages[0].TryGetProperty("id", out var id)
        && id.ValueKind == JsonValueKind.String
        && id.GetString()!.Length > 0);

    private static int? MetaCodeIn(byte[] body) => Read(body, root =>
        root.TryGetProperty("error", out var error)
        && error.ValueKind == JsonValueKind.Object
        && error.TryGetProperty("code", out var code)
        && code.ValueKind == JsonValueKind.Number
        && code.TryGetInt32(out var number)
            ? number
            : (int?)null);

    private static T? Read<T>(byte[] body, Func<JsonElement, T> read)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object ? read(document.RootElement) : default;
        }
        catch (JsonException)
        {
            return default;
        }
    }

    /// <summary>Jeton, modèle, compte, paiement ou quota refusés : rien ne repartira sans une intervention.</summary>
    private void LogRefusal(int status, int? metaCode)
    {
        var needsSomeone = status is (int)HttpStatusCode.Unauthorized or (int)HttpStatusCode.Forbidden
            || metaCode is 190 or 368 or 80007 or 130429 or 130497 or 131031 or 131042 or 131045 or 131048 or 133010
                or (>= 132000 and <= 132999);
        LogRefused(logger, needsSomeone ? LogLevel.Error : LogLevel.Warning, status, metaCode);
    }

    [LoggerMessage(Message = "WhatsApp : envoi du code refusé, HTTP {Status}, code Meta {MetaCode} ")]
    private static partial void LogRefused(ILogger logger, LogLevel level, int status, int? metaCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "WhatsApp : envoi du code en échec ({ErrorType})")]
    private static partial void LogFailed(ILogger logger, string errorType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "WhatsApp : envoi du code incertain (HTTP {Status}), code gardé et compté")]
    private static partial void LogDoubtfulAnswer(ILogger logger, int status);

    [LoggerMessage(Level = LogLevel.Warning, Message = "WhatsApp : envoi du code incertain ({ErrorType}), code gardé et compté")]
    private static partial void LogDoubtfulFailure(ILogger logger, string errorType);
}