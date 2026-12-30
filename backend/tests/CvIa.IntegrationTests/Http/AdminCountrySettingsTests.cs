using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-080 et UC-081 en E2E : moyens de paiement, crédits de bienvenue, langue par défaut et taux USD.</summary>
public sealed class AdminCountrySettingsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Methods = "/api/v1/admin/countries/CM/payment-methods";
    private const string Welcome = "/api/v1/admin/countries/CM/welcome-bonus";
    private const string Language = "/api/v1/admin/countries/CM/default-language";
    private const string Rate = "/api/v1/admin/currencies/XAF/usd-rate";
    private const string WebhookSecret = "test-simulator-secret-0123456789abcdef";
    private static readonly Guid Candidate = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");

    private readonly RecordingOtpSender _otp = new();
    private AdminApi _api = null!;

    public async ValueTask InitializeAsync()
    {
        _api = await AdminApi.Start(
            postgres,
            services =>
            {
                services.RemoveAll<IOtpSender>();
                services.AddSingleton<IOtpSender>(_otp);
                // Le test livre l'outbox lui-même.
                services.RemoveAll<IHostedService>();
            },
            new Dictionary<string, string>
            {
                ["Billing:Payments:EnableSimulator"] = "true",
                ["Billing:Payments:SimulatorWebhookSecret"] = WebhookSecret,
            });
        await _api.AddUser(Candidate, "+237699000000");
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC080_S1_S3_a_pending_payment_is_still_credited_after_the_method_is_closed_then_it_comes_back()
    {
        var paymentId = await StartPayment("orange_money", "om-1");

        Assert.Equal(HttpStatusCode.NoContent, (await SetMethod("orange_money", isOpen: false, confirm: false, version: 0)).Status);
        Assert.Equal(HttpStatusCode.OK, await Confirm(paymentId, 2_500));
        var refused = await _api.Post("/api/v1/me/payments", PaymentBody("orange_money"), "om-2", Candidate);

        Assert.Equal("confirmed", (await _api.Get($"/api/v1/me/payments/{paymentId}", Candidate)).Body.GetProperty("status").GetString());
        Assert.Equal("PAYMENT_METHOD_UNAVAILABLE", AdminApi.Code(refused.Body));
        Assert.Equal(["mtn_momo"], await CandidateMethods());
        var (_, settings) = await _api.Get(Methods);
        Assert.Equal(1, settings.GetProperty("version").GetInt32());
        Assert.Equal([true, false], settings.GetProperty("methods").EnumerateArray().Select(m => m.GetProperty("isOpen").GetBoolean()));

        Assert.Equal(HttpStatusCode.NoContent, (await SetMethod("orange_money", isOpen: true, confirm: false, version: 1)).Status);
        Assert.Equal(["mtn_momo", "orange_money"], await CandidateMethods());
        Assert.Equal(1, await Journaled("payment_method.closed"));
        Assert.Equal(1, await Journaled("payment_method.opened"));
    }

    [Fact]
    public async Task UC080_S2_closing_the_last_method_needs_a_confirmation()
    {
        await SetMethod("orange_money", isOpen: false, confirm: false, version: 0);

        var refused = await SetMethod("mtn_momo", isOpen: false, confirm: false, version: 1);
        var confirmed = await SetMethod("mtn_momo", isOpen: false, confirm: true, version: 1);

        Assert.Equal("LAST_PAYMENT_METHOD_OPEN", AdminApi.Code(refused.Body));
        Assert.Equal(HttpStatusCode.NoContent, confirmed.Status);
        Assert.Empty(await CandidateMethods());
    }

    [Fact]
    public async Task UC080_R1_an_unknown_method_or_country_is_not_found()
    {
        var method = await SetMethod("wave", isOpen: false, confirm: false, version: 0);
        var country = await _api.Get("/api/v1/admin/countries/ZZ/payment-methods");

        Assert.Equal(HttpStatusCode.NotFound, method.Status);
        Assert.Equal("PAYMENT_METHOD_NOT_FOUND", AdminApi.Code(method.Body));
        Assert.Equal(HttpStatusCode.NotFound, country.Status);
    }

    [Fact]
    public async Task UC081_S1_R2_a_number_verified_after_the_change_gets_the_new_bonus_and_the_others_keep_theirs()
    {
        var before = await SignUp("612345678");

        Assert.Equal(HttpStatusCode.NoContent, (await _api.Put(Welcome, """{"credits":10,"version":0}""")).Status);
        var after = await SignUp("612345679");

        Assert.Equal(5, await Balance(before));
        Assert.Equal(10, await Balance(after));
        Assert.Equal(1, await Journaled("country.welcome_bonus_set"));
    }

    [Theory]
    [InlineData(21, HttpStatusCode.UnprocessableEntity)]
    [InlineData(20, HttpStatusCode.NoContent)]
    [InlineData(0, HttpStatusCode.NoContent)]
    public async Task UC081_S2_R1_R3_the_bonus_stays_between_0_and_20(int credits, HttpStatusCode expected)
    {
        var (status, _) = await _api.Put(Welcome, $$"""{"credits":{{credits}},"version":0}""");

        Assert.Equal(expected, status);
    }

    [Fact]
    public async Task UC081_R1_the_default_language_is_changed_with_its_own_version()
    {
        var first = await _api.Put(Language, """{"language":"en","version":0}""");
        var same = await _api.Put(Language, """{"language":"en","version":0}""");
        var stale = await _api.Put(Language, """{"language":"fr","version":0}""");
        var invalid = await _api.Put(Language, """{"language":"de","version":1}""");
        var unknown = await _api.Put("/api/v1/admin/countries/ZZ/default-language", """{"language":"en","version":0}""");

        Assert.Equal(HttpStatusCode.NoContent, first.Status);
        Assert.Equal(HttpStatusCode.NoContent, same.Status);
        Assert.Equal(HttpStatusCode.Conflict, stale.Status);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.Status);
        Assert.Equal("COUNTRY_NOT_FOUND", AdminApi.Code(unknown.Body));
        var cameroon = await CountryRow("CM");
        Assert.Equal("en", cameroon.GetProperty("defaultLanguage").GetString());
        Assert.Equal(1, cameroon.GetProperty("languageVersion").GetInt32());
        Assert.Equal(1, await Journaled("country.default_language_set"));
    }

    [Fact]
    public async Task UC081_every_country_is_listed_with_its_settings()
    {
        var cameroon = await CountryRow("CM");
        var senegal = await CountryRow("SN");

        Assert.Equal("XAF", cameroon.GetProperty("currency").GetString());
        Assert.Equal(5, cameroon.GetProperty("welcomeBonusCredits").GetInt32());
        Assert.Equal(0, cameroon.GetProperty("billingVersion").GetInt32());
        Assert.Equal(600, cameroon.GetProperty("minorPerUsd").GetInt64());
        Assert.Equal(0, cameroon.GetProperty("rateVersion").GetInt32());
        Assert.False(senegal.GetProperty("isActive").GetBoolean());
        Assert.Equal(("XOF", 5), (senegal.GetProperty("currency").GetString(), senegal.GetProperty("welcomeBonusCredits").GetInt32()));
        var ghana = await CountryRow("GH");
        Assert.Equal(JsonValueKind.Null, ghana.GetProperty("currency").ValueKind);
        Assert.Equal(JsonValueKind.Null, ghana.GetProperty("rateVersion").ValueKind);
    }

    [Fact]
    public async Task UC115_R1_a_prepared_operator_is_closed_and_opens_only_once_activated_by_the_provider()
    {
        const string prepared = "/api/v1/admin/countries/CI/payment-methods";
        var before = (await _api.Get(prepared)).Body.GetProperty("methods").EnumerateArray()
            .Select(m => (m.GetProperty("method").GetString(), m.GetProperty("isOpen").GetBoolean()));
        Assert.Equal([("orange_money", false), ("mtn_momo", false), ("wave", false), ("moov_money", false)], before);

        // Notch Pay n'est pas branché ici : rien ne peut être activé.
        await _api.Execute("UPDATE payment_methods SET provider = 'notchpay' WHERE country_code = 'CI' AND method = 'wave'");
        const string open = """{"isOpen":true,"confirmCloseTopUp":false,"version":0}""";
        var refused = await _api.Put($"{prepared}/wave", open);
        var accepted = await _api.Put($"{prepared}/orange_money", open);

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PAYMENT_METHOD_NOT_ACTIVATED"), (refused.Status, AdminApi.Code(refused.Body)));
        Assert.Equal(HttpStatusCode.NoContent, accepted.Status);
        Assert.Equal(1, await Journaled("payment_method.opened"));
    }

    [Fact]
    public async Task Q13_the_rate_of_a_currency_is_set_by_its_version_within_bounds()
    {
        var first = await _api.Put(Rate, """{"minorPerUsd":610,"version":0}""");
        var stale = await _api.Put(Rate, """{"minorPerUsd":620,"version":0}""");
        var zero = await _api.Put(Rate, """{"minorPerUsd":0,"version":1}""");
        var unknown = await _api.Put("/api/v1/admin/currencies/ZZZ/usd-rate", """{"minorPerUsd":10,"version":0}""");

        Assert.Equal(HttpStatusCode.NoContent, first.Status);
        Assert.Equal(HttpStatusCode.Conflict, stale.Status);
        Assert.Equal("USD_RATE_OUT_OF_RANGE", AdminApi.Code(zero.Body));
        Assert.Equal("CURRENCY_NOT_FOUND", AdminApi.Code(unknown.Body));
        Assert.Equal(610, (await CountryRow("CM")).GetProperty("minorPerUsd").GetInt64());
        Assert.Equal(1, await Journaled("currency.usd_rate_set"));
    }

    [Fact]
    public async Task Q13_the_first_rate_of_a_currency_is_created()
    {
        await _api.Execute("INSERT INTO billing_countries (country_code, welcome_bonus_credits, currency) VALUES ('GH', 0, 'GHS')");

        var (status, _) = await _api.Put("/api/v1/admin/currencies/GHS/usd-rate", """{"minorPerUsd":605,"version":0}""");

        Assert.Equal(HttpStatusCode.NoContent, status);
        var ghana = await CountryRow("GH");
        Assert.Equal(605, ghana.GetProperty("minorPerUsd").GetInt64());
        Assert.Equal(1, ghana.GetProperty("rateVersion").GetInt32());
    }

    [Fact]
    public async Task A_candidate_and_a_visitor_cannot_touch_the_settings()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _api.Get("/api/v1/admin/countries", Candidate)).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.Put(Welcome, """{"credits":10,"version":0}""", Candidate)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Put(Rate, """{"minorPerUsd":610,"version":0}""", Guid.Empty)).Status);
    }

    private static string PaymentBody(string method) =>
        $$"""{"packId":"0193f2c0-0000-7000-8000-000000000002","credits":30,"priceMinor":2500,"method":"{{method}}","payerNationalNumber":"699887766"}""";

    private Task<(HttpStatusCode Status, JsonElement Body)> SetMethod(string method, bool isOpen, bool confirm, int version) =>
        _api.Put($"{Methods}/{method}", JsonSerializer.Serialize(new { isOpen, confirmCloseTopUp = confirm, version }));

    private async Task<List<string?>> CandidateMethods() =>
        [.. (await _api.Get("/api/v1/me/payment-methods", Candidate)).Body.GetProperty("methods").EnumerateArray().Select(m => m.GetString())];

    private async Task<JsonElement> CountryRow(string code) =>
        (await _api.Get("/api/v1/admin/countries")).Body.GetProperty("countries").EnumerateArray()
            .Single(c => c.GetProperty("code").GetString() == code);

    private async Task<Guid> StartPayment(string method, string key)
    {
        var (status, body) = await _api.Post("/api/v1/me/payments", PaymentBody(method), key, Candidate);
        Assert.Equal(HttpStatusCode.Created, status);
        return body.GetProperty("paymentId").GetGuid();
    }

    private async Task<HttpStatusCode> Confirm(Guid paymentId, long amountMinor)
    {
        var json = $$"""{"paymentId":"{{paymentId}}","status":"confirmed","amountMinor":{{amountMinor}},"currency":"XAF"}""";
        using var client = _api.Factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/payments/simulator")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
        request.Headers.Add(
            "X-Simulator-Signature",
            Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(WebhookSecret), Encoding.UTF8.GetBytes(json))));
        using var response = await client.SendAsync(request, TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    /// <summary>Inscription par OTP, puis livraison de l'outbox (les crédits de bienvenue). Rend l'id du compte.</summary>
    private async Task<Guid> SignUp(string nationalNumber)
    {
        using var client = _api.Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Json("/api/v1/auth/otp/request",
            $$"""{"countryCode":"CM","nationalNumber":"{{nationalNumber}}","channel":"whatsapp","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""");
        using var requested = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
        var device = requested.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_device=", StringComparison.Ordinal)).Split(';')[0];

        using var verify = Json("/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237{{nationalNumber}}","code":"{{_otp.Sent[^1].Code}}"}""");
        verify.Headers.Add("Cookie", device);
        using var verified = await client.SendAsync(verify, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);

        var outbox = _api.Factory.Services.GetRequiredService<OutboxProcessor>();
        while (await outbox.ProcessBatch(TestContext.Current.CancellationToken) > 0)
        {
        }

        return await _api.Scalar<Guid>($"SELECT id FROM users WHERE phone_number = '+237{nationalNumber}'");
    }

    private async Task<int> Balance(Guid userId) =>
        await _api.Scalar<int>($"SELECT available FROM credit_balances WHERE user_id = '{userId}'");

    private static HttpRequestMessage Json(string url, string json)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        request.Headers.Add("X-CvIa-Request", "1");
        return request;
    }

    private Task<long> Journaled(string action) =>
        _api.Scalar<long>($"SELECT count(*) FROM admin_audit_entries WHERE action = '{action}'");
}