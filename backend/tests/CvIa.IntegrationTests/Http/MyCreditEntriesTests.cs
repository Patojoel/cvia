using System.Net;
using System.Text.Json;

using CvIa.IntegrationTests.Infrastructure;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-021 R9 : tout l'historique des crédits, page par page.</summary>
public sealed class MyCreditEntriesTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Url = "/api/v1/me/credits/entries";
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private CandidateApi _api = null!;

    public async ValueTask InitializeAsync() => _api = await CandidateApi.Start(postgres, Start);

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task R9_every_movement_can_be_reached_even_beyond_the_last_fifty()
    {
        var access = await WithPurchases(63);

        var first = await _api.Read(access, Url);
        var last = await _api.Read(access, $"{Url}?page=7&size=10");

        Assert.Equal(63, first.GetProperty("total").GetInt32());
        Assert.Equal(1, first.GetProperty("page").GetInt32());
        Assert.Equal(Enumerable.Range(0, 10).Select(i => 63 - i), Amounts(first));
        Assert.Equal([3, 2, 1], Amounts(last));
    }

    [Fact]
    public async Task R9_the_pages_follow_each_other_without_a_gap_or_a_double()
    {
        var access = await WithPurchases(25);

        var pages = new List<int>();
        foreach (var page in new[] { 1, 2, 3 })
        {
            pages.AddRange(Amounts(await _api.Read(access, $"{Url}?page={page}&size=10")));
        }

        Assert.Equal(Enumerable.Range(0, 25).Select(i => 25 - i), pages);
    }

    [Fact]
    public async Task A_page_after_the_last_one_gives_the_last_one()
    {
        var access = await WithPurchases(12);

        var body = await _api.Read(access, $"{Url}?page=2147483647&size=10");

        Assert.Equal(2, body.GetProperty("page").GetInt32());
        Assert.Equal([2, 1], Amounts(body));
    }

    [Fact]
    public async Task UC024_R3_an_expiry_that_took_nothing_is_neither_shown_nor_counted()
    {
        var access = await WithPurchases(1);
        await Entry(await _api.UserId(access), "expiry", 0, minutes: 90);

        var body = await _api.Read(access, Url);

        Assert.Equal(1, body.GetProperty("total").GetInt32());
        Assert.Equal([1], Amounts(body));
    }

    [Fact]
    public async Task R8_another_account_neither_sees_nor_counts_these_movements()
    {
        await WithPurchases(12);

        var body = await _api.Read(await _api.SignUp("655555555"), $"{Url}?page=2");

        // Seulement son bonus de bienvenue, sur son unique page.
        Assert.Equal(1, body.GetProperty("total").GetInt32());
        Assert.Equal(1, body.GetProperty("page").GetInt32());
        Assert.Equal("welcome_bonus", Assert.Single(body.GetProperty("entries").EnumerateArray()).GetProperty("kind").GetString());
    }

    [Fact]
    public async Task R8_the_history_is_read_only_by_a_signed_in_user()
    {
        using var response = await _api.Send(null, HttpMethod.Get, Url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?page=-1")]
    [InlineData("?size=0")]
    [InlineData("?size=51")]
    public async Task A_page_that_is_not_understood_is_refused(string query)
    {
        using var response = await _api.Send(await _api.SignUp(), HttpMethod.Get, Url + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Too_many_readings_by_one_account_wait_without_blocking_another()
    {
        await using var api = await CandidateApi.Start(postgres, Start, settings: new() { ["RateLimiting:MyHistoriesPerUserPerMinute"] = "2" });
        var access = await api.SignUp();
        var other = await api.SignUp("655555555");

        await api.Read(access, Url);
        await api.Read(access, Url);
        using var third = await api.Send(access, HttpMethod.Get, Url);

        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.Equal(1, (await api.Read(other, Url)).GetProperty("page").GetInt32());
    }

    /// <summary>Des achats de 1, 2, 3… crédits, un par minute : le montant dit le rang.</summary>
    private async Task<string> WithPurchases(int count)
    {
        var access = await _api.SignUp();
        var userId = await _api.UserId(access);
        await _api.Sql($"DELETE FROM credit_entries WHERE user_id = '{userId}'");
        for (var i = 1; i <= count; i++)
        {
            await Entry(userId, "purchase", i, minutes: i);
        }

        return access;
    }

    private Task<int> Entry(Guid userId, string kind, int amount, int minutes) => _api.Sql(
        "INSERT INTO credit_entries (id, user_id, kind, amount, source_id, expires_at, created_at) " +
        $"VALUES ('{Guid.CreateVersion7()}', '{userId}', '{kind}', {amount}, '{Guid.CreateVersion7()}', NULL, '{Start.AddMinutes(minutes):O}')");

    private static IEnumerable<int> Amounts(JsonElement body) =>
        body.GetProperty("entries").EnumerateArray().Select(entry => entry.GetProperty("amount").GetInt32());
}