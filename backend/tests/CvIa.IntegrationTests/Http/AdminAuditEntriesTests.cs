using System.Net;
using System.Text.Json;

using CvIa.IntegrationTests.Infrastructure;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-086 en E2E : la liste du journal d'administration.</summary>
public sealed class AdminAuditEntriesTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Url = "/api/v1/admin/audit-entries";
    private static readonly Guid Price = Guid.Parse("0193d5a0-0000-7000-8000-0000000000e1");
    private static readonly Guid First = Guid.Parse("0193d5a0-0000-7000-8000-0000000000e2");
    private static readonly Guid Second = Guid.Parse("0193d5a0-0000-7000-8000-0000000000e3");
    private static readonly Guid Third = Guid.Parse("0193d5a0-0000-7000-8000-0000000000e4");

    private AdminApi _api = null!;

    public async ValueTask InitializeAsync()
    {
        _api = await AdminApi.Start(postgres);
        // La ligne « rôle accordé » de la mise en place est datée d'aujourd'hui : les lignes du test sont plus anciennes.
        await Entry(Price, "credit_pack.revised", "2026-01-02T08:00:00Z", reason: null);
        await Entry(First, "credits.adjusted", "2026-01-01T08:00:00Z", reason: "Tâche non rendue");
        await Entry(Second, "credits.adjusted", "2026-01-03T08:00:00Z", reason: "Paiement non crédité");
        await Entry(Third, "credits.adjusted", "2026-01-04T08:00:00Z", reason: "Geste commercial");
        await _api.Execute($"INSERT INTO admin_audit_changes (entry_id, field, before, after) VALUES ('{Price}', 'price_minor', '2500', '3000')");
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task S1_R1_the_corrections_are_listed_from_the_most_recent_to_the_oldest()
    {
        var (status, body) = await _api.Get($"{Url}?action=credits.adjusted");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal([Third, Second, First], Ids(body));
        var newest = body.GetProperty("entries")[0];
        Assert.Equal("Geste commercial", newest.GetProperty("reason").GetString());
        Assert.Equal(AdminApi.AdminId, newest.GetProperty("actorId").GetGuid());
        Assert.Equal(3, body.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task R1_each_line_says_what_changed_and_an_operator_line_has_no_actor()
    {
        var (_, body) = await _api.Get(Url);

        var entries = body.GetProperty("entries").EnumerateArray().ToList();
        Assert.Equal(5, entries.Count);
        Assert.Equal("admin_role.granted", entries[0].GetProperty("action").GetString());
        Assert.Equal(JsonValueKind.Null, entries[0].GetProperty("actorId").ValueKind);
        var price = entries.Single(e => e.GetProperty("id").GetGuid() == Price);
        var change = Assert.Single(price.GetProperty("changes").EnumerateArray());
        Assert.Equal("price_minor", change.GetProperty("field").GetString());
        Assert.Equal("2500", change.GetProperty("before").GetString());
        Assert.Equal("3000", change.GetProperty("after").GetString());
    }

    [Fact]
    public async Task R1_the_next_page_goes_on_where_the_first_stopped_and_the_total_follows_the_filter()
    {
        var (_, first) = await _api.Get($"{Url}?action=credits.adjusted&size=2");

        var (status, second) = await _api.Get($"{Url}?action=credits.adjusted&size=2&page=2");

        Assert.Equal([Third, Second], Ids(first));
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal([First], Ids(second));
        Assert.Equal(3, first.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task A_page_after_the_last_one_gives_the_last_one()
    {
        var (_, body) = await _api.Get($"{Url}?action=credits.adjusted&size=2&page=9");

        Assert.Equal(2, body.GetProperty("page").GetInt32());
        Assert.Equal([First], Ids(body));
    }

    [Theory]
    [InlineData("?action=nothing.known")]
    [InlineData("?size=0")]
    [InlineData("?size=51")]
    [InlineData("?page=0")]
    public async Task A_filter_that_is_not_understood_is_refused(string query)
    {
        var (status, _) = await _api.Get(Url + query);

        Assert.Equal(HttpStatusCode.BadRequest, status);
    }

    [Fact]
    public async Task S2_R2_the_journal_is_neither_read_by_a_candidate_nor_by_a_visitor()
    {
        var candidate = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");
        await _api.AddUser(candidate, "+237600000002");

        Assert.Equal(HttpStatusCode.NotFound, (await _api.Get(Url, candidate)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Get(Url, Guid.Empty)).Status);
    }

    private static List<Guid> Ids(JsonElement body) =>
        [.. body.GetProperty("entries").EnumerateArray().Select(e => e.GetProperty("id").GetGuid())];

    private Task Entry(Guid id, string action, string at, string? reason) => _api.Execute(
        "INSERT INTO admin_audit_entries (id, actor_id, action, target_id, reason, occurred_at) " +
        $"VALUES ('{id}', '{AdminApi.AdminId}', '{action}', 'CM', {(reason is null ? "NULL" : $"'{reason.Replace("'", "''", StringComparison.Ordinal)}'")}, '{at}')");
}