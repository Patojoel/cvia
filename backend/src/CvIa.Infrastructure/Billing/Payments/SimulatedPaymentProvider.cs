using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using CvIa.Application.Billing.Ports;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.Billing.Payments;

using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Billing.Payments;

/// <summary>
/// Le fournisseur de développement et de test (UC-023 Q1). Le numéro payeur choisit le scénario : fin 0000 refusé, fin 9999 jamais de
/// réponse, fin 1111 indisponible au lancement ; sinon confirmé du montant demandé au bout de quelques secondes. Ses webhooks sont signés
/// par HMAC-SHA256 (en-tête <c>X-Simulator-Signature</c>, hexadécimal). Il garde ses paiements en mémoire, comme le ferait l'opérateur.
/// </summary>
internal sealed class SimulatedPaymentProvider(IOptions<PaymentOptions> options, TimeProvider clock) : IPaymentProvider
{
    public const string ProviderName = "simulator";
    public const string SignatureHeader = "X-Simulator-Signature";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly ConcurrentDictionary<Guid, Collection> _collections = new();

    public string Name => ProviderName;

    public Task<string> RequestCollection(PaymentCollectionRequest request, CancellationToken cancellationToken)
    {
        var scenario = request.PayerPhoneNumber switch
        {
            var n when n.EndsWith("1111", StringComparison.Ordinal) => throw new PaymentUnavailable(),
            var n when n.EndsWith("0000", StringComparison.Ordinal) => Scenario.Refuse,
            var n when n.EndsWith("9999", StringComparison.Ordinal) => Scenario.NeverAnswer,
            _ => Scenario.Confirm,
        };
        _collections[request.PaymentId] = new Collection(scenario, request.AmountMinor, request.Currency, clock.GetUtcNow());
        return Task.FromResult($"sim-{request.PaymentId:N}");
    }

    public Task<PaymentOutcome?> GetOutcome(Guid paymentId, string providerRef, CancellationToken cancellationToken)
    {
        if (!_collections.TryGetValue(paymentId, out var collection)
            || clock.GetUtcNow() < collection.RequestedAt + TimeSpan.FromSeconds(options.Value.SimulatorApproveAfterSeconds))
        {
            return Task.FromResult<PaymentOutcome?>(null);
        }

        return Task.FromResult(collection.Scenario switch
        {
            Scenario.Confirm => PaymentOutcome.Confirmed(collection.AmountMinor, collection.Currency),
            Scenario.Refuse => PaymentOutcome.Refused,
            _ => (PaymentOutcome?)null,
        });
    }

    public PaymentNotification ReadNotification(IReadOnlyDictionary<string, string> headers, byte[] body)
    {
        var secret = options.Value.SimulatorWebhookSecret;
        if (string.IsNullOrEmpty(secret)
            || !headers.TryGetValue(SignatureHeader, out var signature)
            || !IsSignedBy(secret, body, signature))
        {
            throw new PaymentWebhookInvalid();
        }

        Notification? notification;
        try
        {
            notification = JsonSerializer.Deserialize<Notification>(body, Json);
        }
        catch (JsonException)
        {
            throw new PaymentWebhookInvalid();
        }

        return notification switch
        {
            { PaymentId: var id, Status: "confirmed", AmountMinor: > 0, Currency: { Length: 3 } currency } when id != Guid.Empty =>
                new PaymentNotification(id, PaymentOutcome.Confirmed(notification.AmountMinor, currency)),
            { PaymentId: var id, Status: "refused" } when id != Guid.Empty => new PaymentNotification(id, PaymentOutcome.Refused),
            _ => throw new PaymentWebhookInvalid(),
        };
    }

    private static bool IsSignedBy(string secret, byte[] body, string signature)
    {
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
        byte[] presented;
        try
        {
            presented = Convert.FromHexString(signature);
        }
        catch (FormatException)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(expected, presented);
    }

    private enum Scenario
    {
        Confirm,
        Refuse,
        NeverAnswer,
    }

    private sealed record Collection(Scenario Scenario, long AmountMinor, string Currency, DateTimeOffset RequestedAt);

    private sealed record Notification(Guid PaymentId, string? Status, long AmountMinor, string? Currency);
}