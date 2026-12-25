using System.Net;
using System.Text.Json;

using CvIa.IntegrationTests.Infrastructure;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-083 en E2E : le tableau des coûts IA.</summary>
public sealed class AdminAiCostsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Url = "/api/v1/admin/ai-costs";
    private const string Yesterday = "from=2027-01-09T00:00:00Z&to=2027-01-10T00:00:00Z";
    private static readonly Guid Candidate = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");

    private AdminApi _api = null!;

    public async ValueTask InitializeAsync()
    {
        _api = await AdminApi.Start(postgres);
        await _api.AddUser(Candidate, "+237612345678");
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    private async Task<JsonElement> Costs(string query)
    {
        var (status, body) = await _api.Get($"{Url}?{query}");
        Assert.Equal(HttpStatusCode.OK, status);
        return body;
    }

    private static (string?, int, int, long, int, int) Row(JsonElement row) => (
        row.TryGetProperty("key", out var key) ? key.GetString() : null, row.GetProperty("calls").GetInt32(),
        row.GetProperty("actions").GetInt32(), row.GetProperty("knownCostUsdMicros").GetInt64(),
        row.GetProperty("unknownCostCalls").GetInt32(), row.GetProperty("failedCalls").GetInt32());

    // S1 et R1 : une ligne par action, sur la période seulement ; une tâche redemandée compte une action et deux appels.
    [Fact]
    public async Task S1_R1_the_calls_of_the_period_are_added_up_by_action()
    {
        var job = Guid.CreateVersion7();
        await _api.AiCall("2027-01-09T08:00:00Z", cost: 1000, outcome: "output_rejected", job: job);
        await _api.AiCall("2027-01-09T08:00:01Z", cost: 1200, job: job);
        await _api.AiCall("2027-01-09T09:00:00Z", cost: 800);
        await _api.AiCall("2027-01-09T10:00:00Z", action: "offer.read", cost: 100);
        await _api.AiCall("2027-01-08T23:59:59Z", cost: 5000);
        await _api.AiCall("2027-01-10T00:00:00Z", cost: 5000);

        var body = await Costs($"{Yesterday}&groupBy=action");

        Assert.Equal(
            [("cv.letter", 3, 2, 3000L, 0, 1), ("offer.read", 1, 1, 100L, 0, 0)],
            body.GetProperty("rows").EnumerateArray().Select(Row));
        Assert.Equal((null, 4, 3, 3100L, 0, 1), Row(body.GetProperty("totals")));
    }

    [Theory]
    [InlineData("model", "model-b")]
    [InlineData("prompt_version", "cv-assistant/v9")]
    [InlineData("country", "SN")]
    [InlineData("language", "en")]
    public async Task R1_the_calls_can_be_grouped_by_model_prompt_version_country_or_language(string groupBy, string key)
    {
        await _api.AiCall("2027-01-09T08:00:00Z", model: "model-b", version: "cv-assistant/v9", country: "SN", language: "en");

        var body = await Costs($"{Yesterday}&groupBy={groupBy}");

        Assert.Equal(key, Assert.Single(body.GetProperty("rows").EnumerateArray()).GetProperty("key").GetString());
    }

    // S3 et R3.
    [Fact]
    public async Task S3_R3_calls_without_a_known_cost_are_counted_apart()
    {
        await _api.AiCall("2027-01-09T08:00:00Z", cost: null);
        await _api.AiCall("2027-01-09T09:00:00Z", cost: null);
        await _api.AiCall("2027-01-09T10:00:00Z", cost: 500);

        var totals = (await Costs($"{Yesterday}&groupBy=action")).GetProperty("totals");

        Assert.Equal((null, 3, 3, 500L, 2, 0), Row(totals));
        Assert.Equal(1, totals.GetProperty("actionsWithKnownCost").GetInt32());
    }

    // S2 et R2 : 12 USD d'IA, 250 000 FCFA confirmés à 600 FCFA le dollar, soit 416,67 USD ; 12 / 416,67 = 0,0288.
    [Fact]
    public async Task S2_R2_the_cost_is_set_against_the_confirmed_revenue_of_the_period()
    {
        await _api.AiCall("2027-01-09T08:00:00Z", cost: 12_000_000);
        await _api.ConfirmedPayment(Candidate, "2027-01-09T12:00:00Z", amountMinor: 250_000);
        await _api.ConfirmedPayment(Candidate, "2027-01-11T12:00:00Z", amountMinor: 90_000);

        var body = await Costs($"{Yesterday}&groupBy=action");

        var revenue = Assert.Single(body.GetProperty("revenue").EnumerateArray());
        Assert.Equal(
            ("XAF", 250_000L, 600L),
            (revenue.GetProperty("currency").GetString(), revenue.GetProperty("amountMinor").GetInt64(), revenue.GetProperty("minorPerUsd").GetInt64()));
        Assert.Equal(0.0288m, body.GetProperty("costToRevenueRatio").GetDecimal());
    }

    [Fact]
    public async Task R2_without_an_exchange_rate_the_ratio_is_not_computed()
    {
        await _api.Execute("DELETE FROM usd_exchange_rates");
        await _api.AiCall("2027-01-09T08:00:00Z");
        await _api.ConfirmedPayment(Candidate, "2027-01-09T12:00:00Z");

        var body = await Costs($"{Yesterday}&groupBy=action");

        Assert.Equal(JsonValueKind.Null, body.GetProperty("costToRevenueRatio").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("revenue")[0].GetProperty("minorPerUsd").ValueKind);
    }

    [Fact]
    public async Task S4_a_period_without_any_call_is_empty()
    {
        var body = await Costs($"{Yesterday}&groupBy=action");

        Assert.Equal(0, body.GetProperty("rows").GetArrayLength());
        Assert.Equal((null, 0, 0, 0L, 0, 0), Row(body.GetProperty("totals")));
        Assert.Equal(JsonValueKind.Null, body.GetProperty("costToRevenueRatio").ValueKind);
    }

    [Theory]
    [InlineData("to=2027-01-10T00:00:00Z&groupBy=action")]
    [InlineData("from=2027-01-10T00:00:00Z&to=2027-01-10T00:00:00Z&groupBy=action")]
    [InlineData("from=2026-01-01T00:00:00Z&to=2027-01-10T00:00:00Z&groupBy=action")]
    [InlineData(Yesterday + "&groupBy=user_id")]
    [InlineData(Yesterday)]
    public async Task A_period_or_a_grouping_that_is_not_allowed_is_refused(string query) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _api.Get($"{Url}?{query}")).Status);

    // RC1.
    [Fact]
    public async Task RC1_the_costs_are_hidden_from_a_candidate() =>
        Assert.Equal(HttpStatusCode.NotFound, (await _api.Get($"{Url}?{Yesterday}&groupBy=action", asUser: Candidate)).Status);
}