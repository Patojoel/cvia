using System.Net;
using System.Text.Json;

using CvIa.IntegrationTests.Infrastructure;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-085 en E2E : les indicateurs de la bêta.</summary>
public sealed class AdminBetaMetricsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Url = "/api/v1/admin/beta-metrics";
    private const string January = "from=2027-01-01T00:00:00Z&to=2027-01-31T00:00:00Z";

    private AdminApi _api = null!;

    public async ValueTask InitializeAsync() => _api = await AdminApi.Start(postgres);

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    private static Guid Account(int number) => Guid.Parse($"0193d5a0-0000-7000-8000-0000000{number:D5}");

    private async Task<Guid> Registered(int number, string at = "2027-01-05T10:00:00Z", string language = "fr")
    {
        var id = Account(number);
        await _api.AddUser(id, $"+2376100{number:D5}", language);
        await _api.Execute($"INSERT INTO user_registrations (user_id, terms_version, terms_accepted_at) VALUES ('{id}', '1', '{at}')");
        return id;
    }

    private Task WithGlobalCv(Guid userId) => _api.Execute(
        "INSERT INTO global_cvs (id, user_id, content, schema_version, updated_at, version) " +
        $"VALUES ('{Guid.CreateVersion7()}', '{userId}', '{{}}'::jsonb, 1, now(), 0)");

    /// <summary>Une tâche finie ; rend son id.</summary>
    private async Task<Guid> Job(Guid userId, string kind, string outcome, string at = "2027-01-10T10:00:00Z")
    {
        var job = Guid.CreateVersion7();
        await _api.Execute($"""
            INSERT INTO ai_jobs (id, user_id, kind, idempotency_key, requested_at) VALUES ('{job}', '{userId}', '{kind}', '{job}', '{at}');
            INSERT INTO ai_job_completed_steps (job_id, user_id, outcome, completed_at) VALUES ('{job}', '{userId}', '{outcome}', '{at}')
            """);
        return job;
    }

    private async Task Offer(Guid userId, string source, string outcome)
    {
        var job = await Job(userId, "offer.read", outcome);
        await _api.Execute(
            "INSERT INTO job_offers (id, user_id, source, job_id, created_at, version) " +
            $"VALUES ('{Guid.CreateVersion7()}', '{userId}', '{source}', '{job}', '2027-01-10T10:00:00Z', 0)");
    }

    private async Task TailoredCv(Guid userId, string createdAt = "2027-01-12T10:00:00Z")
    {
        var offer = Guid.CreateVersion7();
        var cv = Guid.CreateVersion7();
        var read = await Job(userId, "offer.read", "succeeded");
        var written = await Job(userId, "cv.tailor", "succeeded");
        await _api.Execute($$"""
            INSERT INTO job_offers (id, user_id, source, job_id, created_at, version)
            VALUES ('{{offer}}', '{{userId}}', 'text', '{{read}}', '{{createdAt}}', 0);
            INSERT INTO tailored_cvs (id, user_id, offer_id, job_id, title, created_at, version)
            VALUES ('{{cv}}', '{{userId}}', '{{offer}}', '{{written}}', 'CV', '{{createdAt}}', 0);
            INSERT INTO tailored_cv_contents (tailored_cv_id, user_id, document, schema_version, language, score_before, score_after)
            VALUES ('{{cv}}', '{{userId}}', '{}'::jsonb, 1, 'fr', 10, 20)
            """);
    }

    private async Task<Dictionary<string, JsonElement>> Metrics(string query = January)
    {
        var (status, body) = await _api.Get($"{Url}?{query}");
        Assert.Equal(HttpStatusCode.OK, status);
        return body.GetProperty("metrics").EnumerateArray().ToDictionary(m => m.GetProperty("code").GetString()!);
    }

    private static (long?, long?, decimal?, decimal) Values(JsonElement metric) => (
        Number(metric, "numerator") is { } n ? (long)n : null, Number(metric, "denominator") is { } d ? (long)d : null,
        Number(metric, "value"), metric.GetProperty("target").GetDecimal());

    private static decimal? Number(JsonElement metric, string name) =>
        metric.GetProperty(name).ValueKind == JsonValueKind.Null ? null : metric.GetProperty(name).GetDecimal();

    // S1 : 100 inscrits dont 58 avec un CV global.
    [Fact]
    public async Task S1_activation_is_the_share_of_the_registered_who_finished_their_global_cv()
    {
        await _api.Execute("""
            INSERT INTO users (id, country_code, ui_language, phone_number, version)
            SELECT ('0193d5a0-0000-7000-9000-' || lpad(i::text, 12, '0'))::uuid, 'CM', 'fr', '+23762' || lpad(i::text, 7, '0'), 0
            FROM generate_series(1, 100) i;
            INSERT INTO user_registrations (user_id, terms_version, terms_accepted_at)
            SELECT ('0193d5a0-0000-7000-9000-' || lpad(i::text, 12, '0'))::uuid, '1', '2027-01-05T10:00:00Z' FROM generate_series(1, 100) i;
            INSERT INTO global_cvs (id, user_id, content, schema_version, updated_at, version)
            SELECT gen_random_uuid(), ('0193d5a0-0000-7000-9000-' || lpad(i::text, 12, '0'))::uuid, '{}'::jsonb, 1, now(), 0
            FROM generate_series(1, 58) i
            """);
        await WithGlobalCv(await Registered(1, at: "2026-12-31T23:59:59Z"));

        Assert.Equal((58, 100, 0.58m, 0.60m), Values((await Metrics())["activation"]));
    }

    [Fact]
    public async Task R1_conversion_and_repurchase_follow_the_confirmed_payments()
    {
        var buysTwice = await Registered(1);
        var buysOnce = await Registered(2);
        var comesBackTooLate = await Registered(3);
        await Registered(4);
        await _api.ConfirmedPayment(buysTwice, "2027-01-06T10:00:00Z");
        await _api.ConfirmedPayment(buysTwice, "2027-03-07T10:00:00Z");
        await _api.ConfirmedPayment(buysOnce, "2027-01-07T10:00:00Z");
        await _api.ConfirmedPayment(comesBackTooLate, "2027-01-08T10:00:00Z");
        await _api.ConfirmedPayment(comesBackTooLate, "2027-03-10T10:00:00Z");

        var metrics = await Metrics();

        Assert.Equal((3, 4, 0.75m, 0.10m), Values(metrics["conversion"]));
        // 60 jours tout juste comptent ; 61, non.
        Assert.Equal((1, 3, 0.3333m, 0.35m), Values(metrics["repurchase"]));
    }

    [Fact]
    public async Task R1_the_tailored_cvs_are_counted_per_payer_and_per_month_of_30_days()
    {
        var payer = await Registered(1);
        var free = await Registered(2);
        await _api.ConfirmedPayment(payer, "2027-01-06T10:00:00Z");
        await TailoredCv(payer);
        await TailoredCv(payer);
        await TailoredCv(free);

        // 2 CV pour 1 payeur sur 30 jours.
        Assert.Equal((2, 1, 2m, 3m), Values((await Metrics())["tailored_cvs_per_payer_month"]));
    }

    [Fact]
    public async Task R1_link_reading_failures_are_counted_on_finished_readings_of_links_only()
    {
        var candidate = await Registered(1);
        await Offer(candidate, "link", "failed");
        await Offer(candidate, "link", "succeeded");
        await Offer(candidate, "link", "succeeded");
        await Offer(candidate, "link", "succeeded");
        await Offer(candidate, "text", "failed");

        Assert.Equal((1, 4, 0.25m, 0.30m), Values((await Metrics())["link_read_failure"]));
    }

    // 6 USD d'IA, 6 000 FCFA à 600 FCFA le dollar, soit 10 USD.
    [Fact]
    public async Task R1_the_ai_cost_is_set_against_the_revenue()
    {
        var candidate = await Registered(1);
        await _api.ConfirmedPayment(candidate, "2027-01-06T10:00:00Z", amountMinor: 6000);
        await _api.AiCall("2027-01-09T08:00:00Z", cost: 6_000_000);

        Assert.Equal((6_000_000, 10_000_000, 0.6m, 0.30m), Values((await Metrics())["ai_cost_to_revenue"]));
    }

    // UC-082 R7 : sans tarif, le coût est inconnu ; l'indicateur ne doit pas annoncer « 0 % ».
    [Fact]
    public async Task R1_an_unknown_cost_leaves_the_ai_cost_indicator_without_a_value()
    {
        var candidate = await Registered(1);
        await _api.ConfirmedPayment(candidate, "2027-01-06T10:00:00Z", amountMinor: 6000);
        await _api.AiCall("2027-01-09T08:00:00Z", cost: 1_000_000);
        await _api.AiCall("2027-01-09T08:00:00Z", cost: null, outcome: "provider_failed");
        Assert.Equal((1_000_000, 10_000_000, 0.1m, 0.30m), Values((await Metrics())["ai_cost_to_revenue"]));

        await _api.AiCall("2027-01-09T08:00:00Z", cost: null);

        var metric = (await Metrics())["ai_cost_to_revenue"];
        Assert.Equal(JsonValueKind.Null, metric.GetProperty("numerator").ValueKind);
        Assert.Equal(JsonValueKind.Null, metric.GetProperty("value").ValueKind);
    }

    // S3.
    [Fact]
    public async Task S3_R1_the_indicators_can_be_limited_to_a_language_and_a_country()
    {
        await WithGlobalCv(await Registered(1, language: "en"));
        await Registered(2);
        await _api.AiCall("2027-01-09T08:00:00Z", cost: 100, language: "en");
        await _api.AiCall("2027-01-09T08:00:00Z", cost: 900);

        var english = await Metrics($"{January}&language=en&countryCode=CM");
        var elsewhere = await Metrics($"{January}&countryCode=SN");

        Assert.Equal((1, 1, 1m, 0.60m), Values(english["activation"]));
        Assert.Equal(100, english["ai_cost_to_revenue"].GetProperty("numerator").GetInt64());
        Assert.Equal((0, 0, null, 0.60m), Values(elsewhere["activation"]));
    }

    // UC-106 : le parrainage se mesure depuis qu'il existe.
    [Fact]
    public async Task R3_referral_is_the_share_of_the_registered_who_gave_a_code()
    {
        var referrer = await Registered(1, at: "2026-12-01T10:00:00Z");
        var referred = await Registered(2);
        await Registered(3);
        await _api.Execute($"INSERT INTO referrals (user_id, referrer_id, referred_at) VALUES ('{referred}', '{referrer}', now())");

        Assert.Equal((1, 2, 0.5m, 0.20m), Values((await Metrics())["referral"]));
    }

    // S2 et R3.
    [Fact]
    public async Task S2_R3_what_cannot_be_measured_is_said_so()
    {
        var metrics = await Metrics();

        foreach (var code in (string[])["satisfaction", "time_to_first_pdf"])
        {
            Assert.False(metrics[code].GetProperty("measured").GetBoolean());
            Assert.Null(Number(metrics[code], "value"));
        }

        Assert.True(metrics["activation"].GetProperty("measured").GetBoolean());
        Assert.Equal((0, 0, null, 0.60m), Values(metrics["activation"]));
    }

    [Theory]
    [InlineData("to=2027-01-31T00:00:00Z")]
    [InlineData("from=2027-01-31T00:00:00Z&to=2027-01-01T00:00:00Z")]
    [InlineData(January + "&language=de")]
    [InlineData(January + "&countryCode=CMR")]
    public async Task A_period_or_a_filter_that_is_not_allowed_is_refused(string query) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _api.Get($"{Url}?{query}")).Status);

    // RC1, R4.
    [Fact]
    public async Task RC1_the_indicators_are_hidden_from_a_candidate()
    {
        var candidate = await Registered(1);

        Assert.Equal(HttpStatusCode.NotFound, (await _api.Get($"{Url}?{January}", asUser: candidate)).Status);
    }
}