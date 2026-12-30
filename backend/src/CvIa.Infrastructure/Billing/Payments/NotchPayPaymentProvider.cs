using System.Net;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using CvIa.Application.Billing.Ports;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Billing.Payments;

/// <summary>
/// UC-023 : Notch Pay. L'encaissement est initialisé puis débité ; l'état se relit toujours chez lui. Les journaux ne portent que l'étape,
/// le code HTTP ou la nature de l'échec, et notre id de paiement : jamais de numéro, de clé ni de corps.
/// </summary>
internal sealed partial class NotchPayPaymentProvider(
    IHttpClientFactory clients, IOptions<PaymentOptions> options, IHostEnvironment environment, IPaymentAlerts alerts,
    ILogger<NotchPayPaymentProvider> logger)
    : IPaymentProvider
{
    public const string ProviderName = "notchpay";
    public const string ClientName = "notchpay";
    public const string SignatureHeader = "x-notch-signature";

    private const int MaxResponseBytes = 64 * 1024;

    /// <summary>Neutre : aucune donnée personnelle ne part avec la demande.</summary>
    private const string Description = "Recharge de credits CV IA";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static readonly string[][] ReferencePaths =
        [["data", "reference"], ["data", "id"], ["data", "transaction", "reference"], ["transaction", "reference"]];

    public string Name => ProviderName;

    public static void Configure(HttpClient client, NotchPayOptions settings)
    {
        client.BaseAddress = new Uri(settings.BaseUrl.TrimEnd('/') + "/");
        client.Timeout = TimeSpan.FromSeconds(20);
        client.MaxResponseContentBufferSize = MaxResponseBytes;
    }

    public async Task<string> Prepare(PaymentCollectionRequest request, CancellationToken cancellationToken)
    {
        // Montants sans décimales et opérateurs connus seulement : le reste ne part pas.
        if (ChannelOf(request.CountryCode, request.Method) is null || request.Currency is not ("XAF" or "XOF"))
        {
            throw new PaymentUnavailable();
        }

        return await Initialize(request, cancellationToken);
    }

    /// <summary>UC-115 R1 : la liste de ses opérateurs dit lesquels sont activés sur notre compte.</summary>
    public async Task<bool> IsActivated(string countryCode, PaymentMethod method, CancellationToken cancellationToken)
    {
        if (ChannelOf(countryCode, method) is not { } channel)
        {
            return false;
        }

        try
        {
            using var response = await Send(HttpMethod.Get, "channels", body: null, cancellationToken);
            response.EnsureSuccessStatusCode();
            var list = JsonSerializer.Deserialize<ChannelList>(await response.Content.ReadAsByteArrayAsync(cancellationToken), Json);
            return (list?.Items ?? throw new JsonException("Réponse sans opérateurs.")).Any(c => c is { Active: true } && c.Id == channel);
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            LogChannelsUnread(logger, error.GetType().Name);
            throw new PaymentUnavailable();
        }
    }

    /// <summary>Les opérateurs du franc CFA que Notch Pay liste (vu sur son API le 2026-12-28) ; seuls ceux du Cameroun étaient activés.</summary>
    private static string? ChannelOf(string countryCode, PaymentMethod method) => (countryCode, method) switch
    {
        ("CM", PaymentMethod.MtnMomo) => "cm.mtn",
        ("CM", PaymentMethod.OrangeMoney) => "cm.orange",
        ("CI", PaymentMethod.OrangeMoney) => "ci.orange",
        ("CI", PaymentMethod.MtnMomo) => "ci.mtn",
        ("CI", PaymentMethod.MoovMoney) => "ci.moov",
        ("CI", PaymentMethod.Wave) => "ci.wave",
        ("SN", PaymentMethod.OrangeMoney) => "sn.orange",
        ("SN", PaymentMethod.FreeMoney) => "sn.free",
        ("BJ", PaymentMethod.MtnMomo) => "bj.mtn",
        ("BJ", PaymentMethod.MoovMoney) => "bj.moov",
        ("BF", PaymentMethod.OrangeMoney) => "bf.orange",
        ("BF", PaymentMethod.MoovMoney) => "bf.moov",
        _ => null,
    };

    public async Task<PaymentOutcome?> GetOutcome(Guid paymentId, string providerRef, CancellationToken cancellationToken)
    {
        var transaction = await Read(providerRef, cancellationToken);
        return transaction is not null && Guid.TryParse(transaction.MerchantReference, out var ours) && ours == paymentId
            ? Conclude(transaction, paymentId)
            : null;
    }

    /// <summary>Le corps n'est pas documenté : seul sert la référence qu'il nomme, et l'état est relu chez Notch Pay (UC-023 R8).</summary>
    public async Task<PaymentNotification?> ReadNotification(IReadOnlyDictionary<string, string> headers, byte[] body, CancellationToken cancellationToken)
    {
        if (!headers.TryGetValue(SignatureHeader, out var signature) && IsEndpointCheck(body))
        {
            return null;
        }

        var secret = options.Value.NotchPay.WebhookSecret;
        if (string.IsNullOrEmpty(secret) || signature is null || !WebhookSignature.Matches(secret, body, signature))
        {
            if (signature is not null)
            {
                // Une clé de hachage fausse refuserait tous les vrais messages, et la relance le cacherait.
                LogBadSignature(logger);
            }

            throw new PaymentWebhookInvalid();
        }

        if (ReferenceIn(body) is not { } providerRef)
        {
            LogNoReference(logger);
            return null;
        }

        Transaction transaction;
        try
        {
            transaction = await Read(providerRef, cancellationToken) ?? throw new JsonException("Réponse sans transaction.");
        }
        catch (HttpRequestException error) when (error.StatusCode == HttpStatusCode.NotFound)
        {
            // Souvent deux clés de deux comptes ou de deux modes : sans trace, aucun paiement ne serait confirmé et rien ne le dirait.
            LogUnknownTransaction(logger);
            return null;
        }
        catch (Exception error) when (!cancellationToken.IsCancellationRequested)
        {
            // Un 503 fait renvoyer le message ; la relance redemandera aussi l'état.
            LogWebhookUnread(logger, error.GetType().Name);
            throw new PaymentUnavailable();
        }

        return Guid.TryParse(transaction.MerchantReference, out var paymentId) && Conclude(transaction, paymentId) is { } outcome
            ? new PaymentNotification(paymentId, providerRef, outcome)
            : null;
    }

    /// <summary>Tout échec ici veut dire que rien n'a pu être débité.</summary>
    private async Task<string> Initialize(PaymentCollectionRequest request, CancellationToken cancellationToken)
    {
        const string step = "initialisation";
        try
        {
            var body = new
            {
                Amount = request.AmountMinor,
                request.Currency,
                Phone = request.PayerPhoneNumber,
                Reference = request.PaymentId.ToString(),
                Description,
            };
            using var response = await Send(HttpMethod.Post, "payments", body, cancellationToken);
            if (response.IsSuccessStatusCode
                && await TransactionIn(response, cancellationToken) is { Reference: { } reference } transaction
                && ProviderRefFormat().IsMatch(reference)
                && Guid.TryParse(transaction.MerchantReference, out var ours) && ours == request.PaymentId
                && transaction.Amount == request.AmountMinor
                && transaction.Currency == request.Currency)
            {
                return reference;
            }

            LogRefused(logger, step, (int)response.StatusCode, request.PaymentId);
        }
        catch (Exception error)
        {
            LogFailed(logger, step, error.GetType().Name, request.PaymentId);
        }

        throw new PaymentUnavailable();
    }

    /// <summary>
    /// Un refus net (4xx) n'a rien débité. Tout autre échec laisse un doute : la demande est peut-être sur le téléphone, on garde la
    /// référence et la relance lira l'état.
    /// </summary>
    public async Task Charge(PaymentCollectionRequest request, string providerRef, CancellationToken cancellationToken)
    {
        const string step = "débit";
        HttpStatusCode status;
        try
        {
            var body = new { Channel = ChannelOf(request.CountryCode, request.Method), Data = new { Phone = request.PayerPhoneNumber } };
            using var response = await Send(HttpMethod.Post, PathOf(providerRef), body, cancellationToken);
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            status = response.StatusCode;
        }
        catch (Exception error)
        {
            LogFailed(logger, step, error.GetType().Name, request.PaymentId);
            return;
        }

        LogRefused(logger, step, (int)status, request.PaymentId);
        if ((int)status is >= 400 and < 500 && status is not (HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests))
        {
            throw new PaymentUnavailable();
        }
    }

    private async Task<Transaction?> Read(string providerRef, CancellationToken cancellationToken)
    {
        using var response = await Send(HttpMethod.Get, PathOf(providerRef), body: null, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await TransactionIn(response, cancellationToken);
    }

    private async Task<HttpResponseMessage> Send(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        // La clé publique brute, sans « Bearer ».
        request.Headers.TryAddWithoutValidation("Authorization", options.Value.NotchPay.PublicKey);
        if (body is not null)
        {
            request.Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json");
        }

        return await clients.CreateClient(ClientName).SendAsync(request, cancellationToken);
    }

    private static string PathOf(string providerRef) => $"payments/{Uri.EscapeDataString(providerRef)}";

    private static async Task<Transaction?> TransactionIn(HttpResponseMessage response, CancellationToken cancellationToken) =>
        JsonSerializer.Deserialize<Envelope>(await response.Content.ReadAsByteArrayAsync(cancellationToken), Json)?.Transaction;

    private PaymentOutcome? Conclude(Transaction transaction, Guid paymentId)
    {
        // Second filet après les clés : en Production, de l'argent d'essai ne crédite jamais.
        var sandbox = transaction.Sandbox is { } flag
            && (flag.ValueKind == JsonValueKind.True || (flag.ValueKind == JsonValueKind.Number && flag.TryGetInt32(out var one) && one == 1));
        if (sandbox && environment.IsProduction())
        {
            LogSandbox(logger, paymentId);
            return null;
        }

        var outcome = OutcomeOf(transaction);
        if (outcome is null && transaction.Status == "complete")
        {
            alerts.PaidWithoutCredit(paymentId);
        }

        if (transaction.Status == "refunded")
        {
            alerts.Refunded(paymentId);
        }

        return outcome;
    }

    /// <summary>« expired », « refunded » et les états inconnus ne concluent rien : un refus écrit ne se reprend pas.</summary>
    private static PaymentOutcome? OutcomeOf(Transaction transaction) => transaction.Status switch
    {
        "complete" when transaction is { Amount: > 0 and <= long.MaxValue, Currency: { Length: 3 } currency }
            && decimal.IsInteger(transaction.Amount.Value) => PaymentOutcome.Confirmed((long)transaction.Amount.Value, currency),
        "canceled" or "failed" or "rejected" or "abandoned" => PaymentOutcome.Refused,
        _ => null,
    };

    /// <summary>
    /// Le message que Notch Pay envoie quand on lui déclare ce webhook. Il n'est pas signé et sa documentation n'en parle pas (vu le
    /// 2026-12-27). Il ne nomme aucun paiement : l'accepter ne change rien, le refuser ferait passer le webhook pour injoignable.
    /// </summary>
    private static bool IsEndpointCheck(byte[] body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("type", out var type)
                && type.ValueKind == JsonValueKind.String
                && type.ValueEquals("verification.test");
        }
        catch (Exception error) when (IsUnreadable(error))
        {
            return false;
        }
    }

    /// <summary>Un nom de champ fait d'une moitié d'emoji se lit sans erreur, puis lève <see cref="InvalidOperationException"/> quand on le compare.</summary>
    private static bool IsUnreadable(Exception error) => error is JsonException or InvalidOperationException;

    private static string? ReferenceIn(byte[] body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            foreach (var path in ReferencePaths)
            {
                var element = document.RootElement;
                var found = path.All(name => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out element));
                if (found && element.ValueKind == JsonValueKind.String && element.GetString() is { } text && ProviderRefFormat().IsMatch(text))
                {
                    return text;
                }
            }
        }
        catch (Exception error) when (IsUnreadable(error))
        {
            // Signé mais illisible : rien à terminer.
        }

        return null;
    }

    [GeneratedRegex(@"^trx\.[A-Za-z0-9_]{1,100}\z")]
    private static partial Regex ProviderRefFormat();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notch Pay : {Step} refusée (HTTP {Status}), paiement {PaymentId}")]
    private static partial void LogRefused(ILogger logger, string step, int status, Guid paymentId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notch Pay : {Step} en échec ({ErrorType}), paiement {PaymentId}")]
    private static partial void LogFailed(ILogger logger, string step, string errorType, Guid paymentId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notch Pay : liste des opérateurs non lue ({ErrorType})")]
    private static partial void LogChannelsUnread(ILogger logger, string errorType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notch Pay : état non relu après un webhook ({ErrorType})")]
    private static partial void LogWebhookUnread(ILogger logger, string errorType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notch Pay : webhook signé sur une transaction que sa clé publique ne trouve pas")]
    private static partial void LogUnknownTransaction(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notch Pay : webhook refusé, sa signature ne correspond pas à notre clé de hachage")]
    private static partial void LogBadSignature(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notch Pay : webhook signé sans référence reconnue")]
    private static partial void LogNoReference(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Notch Pay : transaction d'essai ignorée en Production, paiement {PaymentId}")]
    private static partial void LogSandbox(ILogger logger, Guid paymentId);

    private sealed record ChannelList(IReadOnlyList<Channel?>? Items);

    private sealed record Channel(string? Id, bool Active);

    private sealed record Envelope(Transaction? Transaction);

    private sealed record Transaction(
        decimal? Amount,
        string? Currency,
        string? Status,
        string? Reference,
        JsonElement? Sandbox,
        [property: JsonPropertyName("merchant_reference")] string? MerchantReference);
}