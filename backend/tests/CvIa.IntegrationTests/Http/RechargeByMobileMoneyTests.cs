using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Infrastructure.Billing.Payments;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-023 en E2E, avec le simulateur de paiement : lancer, confirmer (webhook signé ou état redemandé), créditer.</summary>
public sealed class RechargeByMobileMoneyTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string PaymentsUrl = "/api/v1/me/payments";
    private const string WebhookUrl = "/api/v1/webhooks/payments/simulator";
    private const string WebhookSecret = "test-simulator-secret-0123456789abcdef";
    private const string StandardPackId = "0193f2c0-0000-7000-8000-000000000002";
    private const string ProPackId = "0193f2c0-0000-7000-8000-000000000003";
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private readonly RecordingOtpSender _otp = new();
    private readonly FakeTimeProvider _time = new(Start);
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(
            connectionString,
            configureServices: services =>
            {
                services.RemoveAll<IOtpSender>();
                services.AddSingleton<IOtpSender>(_otp);
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(_time);
                // Le test livre l'outbox et relance l'état lui-même : aucune tâche de fond ne doit le devancer.
                services.RemoveAll<IHostedService>();
            },
            settings: new Dictionary<string, string>
            {
                ["Billing:Payments:EnableSimulator"] = "true",
                ["Billing:Payments:SimulatorWebhookSecret"] = WebhookSecret,
                ["Billing:Payments:SimulatorApproveAfterSeconds"] = "5",
                ["Billing:Payments:PollAfterSeconds"] = "1",
            });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task R4_the_account_country_offers_mtn_momo_then_orange_money()
    {
        var access = await SignUp("612345678");

        var methods = await GetJson(access, "/api/v1/me/payment-methods");

        Assert.Equal(["mtn_momo", "orange_money"], methods.GetProperty("methods").EnumerateArray().Select(m => m.GetString()));
    }

    [Fact]
    public async Task S1_R8_R12_a_signed_confirmation_confirms_the_payment_and_adds_the_credits_without_expiry()
    {
        var access = await SignUp("612345678");
        await Relay(expected: 2); // inscription : 5 crédits de bienvenue

        var started = await StartPayment(access, "key-1", StandardPackId);
        Assert.Equal(HttpStatusCode.Created, started.Status);
        var paymentId = started.Body.GetProperty("paymentId").GetGuid();
        Assert.Equal($"/api/v1/me/payments/{paymentId}", started.Location);
        Assert.Equal(30, started.Body.GetProperty("credits").GetInt32());
        Assert.Equal(2_500, started.Body.GetProperty("amountMinor").GetInt64());
        Assert.Equal("XAF", started.Body.GetProperty("currency").GetString());
        Assert.Equal("pending", (await Payment(access, paymentId)).GetProperty("status").GetString());

        _time.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(HttpStatusCode.NoContent, await Webhook(paymentId, "confirmed", 2_500, "XAF"));
        Assert.Equal("confirmed", (await Payment(access, paymentId)).GetProperty("status").GetString());

        await Relay(expected: 1);
        var credits = await GetJson(access, "/api/v1/me/credits");
        Assert.Equal(35, credits.GetProperty("balance").GetInt32());
        var purchase = credits.GetProperty("entries").EnumerateArray().First();
        Assert.Equal("purchase", purchase.GetProperty("kind").GetString());
        Assert.Equal(30, purchase.GetProperty("amount").GetInt32());
        Assert.Equal(JsonValueKind.Null, purchase.GetProperty("expiresAt").ValueKind);
    }

    [Fact]
    public async Task S9_R10_a_confirmation_received_twice_credits_once()
    {
        var access = await SignUp("612345678");
        await Relay(expected: 2);
        var paymentId = (await StartPayment(access, "key-1", StandardPackId)).Body.GetProperty("paymentId").GetGuid();

        Assert.Equal(HttpStatusCode.NoContent, await Webhook(paymentId, "confirmed", 2_500, "XAF"));
        Assert.Equal(HttpStatusCode.NoContent, await Webhook(paymentId, "confirmed", 2_500, "XAF"));
        await Relay(expected: 1);

        Assert.Equal(35, (await GetJson(access, "/api/v1/me/credits")).GetProperty("balance").GetInt32());
    }

    [Fact]
    public async Task S8_R9_a_confirmation_of_another_amount_fails_the_payment_and_credits_nothing()
    {
        var access = await SignUp("612345678");
        await Relay(expected: 2);
        var paymentId = (await StartPayment(access, "key-1", StandardPackId)).Body.GetProperty("paymentId").GetGuid();

        Assert.Equal(HttpStatusCode.NoContent, await Webhook(paymentId, "confirmed", 250, "XAF"));

        Assert.Equal("failed", (await Payment(access, paymentId)).GetProperty("status").GetString());
        await Relay(expected: 0);
        Assert.Equal(5, (await GetJson(access, "/api/v1/me/credits")).GetProperty("balance").GetInt32());
    }

    [Fact]
    public async Task S12_R8_a_badly_signed_webhook_is_refused_and_changes_nothing()
    {
        var access = await SignUp("612345678");
        var paymentId = (await StartPayment(access, "key-1", StandardPackId)).Body.GetProperty("paymentId").GetGuid();

        Assert.Equal(HttpStatusCode.Unauthorized, await Webhook(paymentId, "confirmed", 2_500, "XAF", secret: "not-the-secret-0123456789abcdef"));

        Assert.Equal("pending", (await Payment(access, paymentId)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task S10_R11_a_payment_without_answer_expires_after_10_minutes_but_a_late_confirmation_still_credits()
    {
        var access = await SignUp("612345678");
        await Relay(expected: 2);
        var paymentId = (await StartPayment(access, "key-1", StandardPackId)).Body.GetProperty("paymentId").GetGuid();

        _time.Advance(TimeSpan.FromMinutes(10));
        Assert.Equal("expired", (await Payment(access, paymentId)).GetProperty("status").GetString());

        _time.Advance(TimeSpan.FromMinutes(2));
        Assert.Equal(HttpStatusCode.NoContent, await Webhook(paymentId, "confirmed", 2_500, "XAF"));
        await Relay(expected: 1);

        Assert.Equal("confirmed", (await Payment(access, paymentId)).GetProperty("status").GetString());
        Assert.Equal(35, (await GetJson(access, "/api/v1/me/credits")).GetProperty("balance").GetInt32());
    }

    [Fact]
    public async Task S14_R8_without_webhook_the_state_asked_again_to_the_provider_confirms_the_payment()
    {
        var access = await SignUp("612345678");
        var paymentId = (await StartPayment(access, "key-1", StandardPackId)).Body.GetProperty("paymentId").GetGuid();

        Assert.Equal(0, await Reconcile()); // le simulateur n'a pas encore de réponse
        _time.Advance(TimeSpan.FromSeconds(6));
        Assert.Equal(1, await Reconcile());

        Assert.Equal("confirmed", (await Payment(access, paymentId)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task S11_R13_a_refusal_from_the_provider_fails_the_payment()
    {
        var access = await SignUp("612345678");
        var paymentId = (await StartPayment(access, "key-1", StandardPackId, payer: "699990000")).Body.GetProperty("paymentId").GetGuid();

        _time.Advance(TimeSpan.FromSeconds(6));
        Assert.Equal(1, await Reconcile());

        Assert.Equal("failed", (await Payment(access, paymentId)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task S6_R6_a_second_payment_waits_for_the_first_one()
    {
        var access = await SignUp("612345678");
        await StartPayment(access, "key-1", StandardPackId);

        var second = await StartPayment(access, "key-2", ProPackId);

        Assert.Equal(HttpStatusCode.Conflict, second.Status);
        Assert.Equal("PAYMENT_ALREADY_PENDING", second.Body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task S7_R7_the_same_key_replayed_returns_the_same_payment()
    {
        var access = await SignUp("612345678");
        var first = await StartPayment(access, "key-1", StandardPackId);

        var replay = await StartPayment(access, "key-1", StandardPackId);
        var otherPack = await StartPayment(access, "key-1", ProPackId);

        Assert.Equal(HttpStatusCode.Created, replay.Status);
        Assert.Equal(first.Body.GetProperty("paymentId").GetGuid(), replay.Body.GetProperty("paymentId").GetGuid());
        Assert.Equal(HttpStatusCode.Conflict, otherPack.Status);
        Assert.Equal("IDEMPOTENCY_KEY_REUSED", otherPack.Body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task R7_a_payment_without_idempotency_key_is_refused()
    {
        var access = await SignUp("612345678");

        var started = await StartPayment(access, key: null, StandardPackId);

        Assert.Equal(HttpStatusCode.BadRequest, started.Status);
        Assert.Equal("IDEMPOTENCY_KEY_REQUIRED", started.Body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task S3_R2_a_pack_unknown_in_the_account_country_is_not_found()
    {
        var access = await SignUp("612345678");

        var started = await StartPayment(access, "key-1", Guid.CreateVersion7().ToString());

        Assert.Equal(HttpStatusCode.NotFound, started.Status);
        Assert.Equal("CREDIT_PACK_NOT_FOUND", started.Body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task S5_R5_a_payer_number_of_the_wrong_length_is_refused()
    {
        var access = await SignUp("612345678");

        var started = await StartPayment(access, "key-1", StandardPackId, payer: "6998877"); // 7 chiffres : bon format, mauvaise longueur pour le Cameroun (9)

        Assert.Equal(HttpStatusCode.UnprocessableEntity, started.Status);
        Assert.Equal("PAYER_NUMBER_INVALID", started.Body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task S13_R14_I1_an_unavailable_provider_fails_the_payment_and_lets_a_new_attempt_start()
    {
        var access = await SignUp("612345678");

        var down = await StartPayment(access, "key-1", StandardPackId, payer: "699991111");
        var retry = await StartPayment(access, "key-2", StandardPackId);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, down.Status);
        Assert.Equal("PAYMENT_UNAVAILABLE", down.Body.GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.Created, retry.Status); // le paiement en panne est terminé en échec : il ne bloque pas (R6)
    }

    [Fact]
    public async Task R8_another_account_cannot_read_the_payment()
    {
        var access = await SignUp("612345678");
        var paymentId = (await StartPayment(access, "key-1", StandardPackId)).Body.GetProperty("paymentId").GetGuid();
        var other = await SignUp("655555555");

        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{PaymentsUrl}/{paymentId}");
        request.Headers.Add("Cookie", $"cvia_at={other}");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task R8_a_payment_is_started_only_by_a_signed_in_user()
    {
        var started = await StartPayment(access: null, "key-1", StandardPackId);

        Assert.Equal(HttpStatusCode.Unauthorized, started.Status);
    }

    // --- Mise en place ---

    private async Task<string> SignUp(string nationalNumber)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Json(HttpMethod.Post, "/api/v1/auth/otp/request",
            $$"""{"countryCode":"CM","nationalNumber":"{{nationalNumber}}","channel":"sms","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""");
        using var requested = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
        var device = requested.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_device=", StringComparison.Ordinal)).Split(';')[0];

        using var verify = Json(HttpMethod.Post, "/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237{{nationalNumber}}","code":"{{_otp.Sent[^1].Code}}"}""");
        verify.Headers.Add("Cookie", device);
        using var verified = await client.SendAsync(verify, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        var access = verified.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_at=", StringComparison.Ordinal)).Split(';')[0];
        return access["cvia_at=".Length..];
    }

    private async Task<(HttpStatusCode Status, JsonElement Body, string? Location)> StartPayment(
        string? access, string? key, string packId, string method = "mtn_momo", string payer = "699887766")
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Json(HttpMethod.Post, PaymentsUrl, $$"""{"packId":"{{packId}}","credits":{{(packId == ProPackId ? 70 : 30)}},"priceMinor":{{(packId == ProPackId ? 5_000 : 2_500)}},"method":"{{method}}","payerNationalNumber":"{{payer}}"}""");
        if (access is not null)
        {
            request.Headers.Add("Cookie", $"cvia_at={access}");
        }

        if (key is not null)
        {
            request.Headers.Add("Idempotency-Key", key);
        }

        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var body = text.Length == 0 ? default : JsonDocument.Parse(text).RootElement.Clone();
        return (response.StatusCode, body, response.Headers.Location?.ToString());
    }

    private Task<JsonElement> Payment(string access, Guid paymentId) => GetJson(access, $"{PaymentsUrl}/{paymentId}");

    private async Task<JsonElement> GetJson(string access, string url)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Cookie", $"cvia_at={access}");
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.Clone();
    }

    private async Task<HttpStatusCode> Webhook(Guid paymentId, string status, long amountMinor, string currency, string secret = WebhookSecret)
    {
        var json = $$"""{"paymentId":"{{paymentId}}","status":"{{status}}","amountMinor":{{amountMinor}},"currency":"{{currency}}"}""";
        var signature = Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(json)));
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        // Un fournisseur n'envoie ni cookie ni en-tête CSRF.
        using var request = new HttpRequestMessage(HttpMethod.Post, WebhookUrl) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        request.Headers.Add("X-Simulator-Signature", signature);
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    private async Task Relay(int expected)
    {
        var handled = await _factory.Services.GetRequiredService<OutboxProcessor>().ProcessBatch(TestContext.Current.CancellationToken);
        Assert.Equal(expected, handled);
    }

    private Task<int> Reconcile() =>
        _factory.Services.GetRequiredService<PaymentReconciler>().RunOnce(TestContext.Current.CancellationToken);

    private static HttpRequestMessage Json(HttpMethod method, string url, string json)
    {
        var request = new HttpRequestMessage(method, url) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        request.Headers.Add("X-CvIa-Request", "1");
        return request;
    }
}