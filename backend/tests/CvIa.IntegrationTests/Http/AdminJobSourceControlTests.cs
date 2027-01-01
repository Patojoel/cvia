using System.Data.Common;
using System.Net;
using System.Text;
using System.Text.Json;

using CvIa.Api.Shared.Operator;
using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-119 R6 à R9 en E2E : contrôler une source, l'écarter, la remettre à contrôler. Le site est simulé.</summary>
public sealed class AdminJobSourceControlTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Root = "/api/v1/admin/job-catalog";
    private const string ListUrl = "https://a.exemple.test/offres";
    private static readonly Guid Candidate = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");

    private readonly FakeSite _site = new();
    private readonly SqlCapture _sql = new();
    private AdminApi _api = null!;
    private Guid _id;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _api = await Start("lecture@cvia.test");
        await _api.AddUser(Candidate, "+237699000000");
        _id = await Source(_api, "a");
    }

    public async ValueTask DisposeAsync()
    {
        await _api.DisposeAsync();
        _site.Dispose();
    }

    [Fact]
    public async Task UC119_R6_a_source_is_checked_answer_after_answer()
    {
        var (_, imported) = await Get();
        Assert.Equal("""["listUrl","mode","robots","terms","trial"]""", imported.GetProperty("missing").GetRawText());

        await Ok(Put("access", $$"""{"listUrl":"{{ListUrl}}","mode":"html","linkFilter":"/job/"}"""));
        _site.Robots = "User-agent: *\nCrawl-delay: 10\nDisallow: /prive";
        var (status, robots) = await Post("robots-check", null);
        await Ok(Put("terms", """{"verdict":"silent","note":"Rien sur les robots","reviewerName":"Awa","reviewedOn":"2026-12-30"}"""));
        var (_, source) = await Get();

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(("allowed", 10), (robots.GetProperty("verdict").GetString(), robots.GetProperty("delaySeconds").GetInt32()));
        Assert.Equal("https://a.exemple.test/robots.txt CvIaJobReader/1.0 (+lecture@cvia.test)", Assert.Single(_site.Requests));
        Assert.Equal("""["trial"]""", source.GetProperty("missing").GetRawText());
        Assert.Equal("[]", source.GetProperty("refusals").GetRawText());
        Assert.Equal((ListUrl, "html", "/job/", 2), (source.GetProperty("listUrl").GetString(), source.GetProperty("mode").GetString(),
            source.GetProperty("linkFilter").GetString(), source.GetProperty("revision").GetInt32()));
        Assert.Equal("Awa", source.GetProperty("terms").GetProperty("reviewerName").GetString());
        Assert.Equal("2026-12-30", source.GetProperty("terms").GetProperty("reviewedOn").GetString());
    }

    [Fact]
    public async Task UC119_R6_another_address_forgets_the_verdict_of_the_old_one()
    {
        await Ok(Put("access", $$"""{"listUrl":"{{ListUrl}}","mode":"html"}"""));
        await Post("robots-check", null);

        await Ok(Put("access", """{"listUrl":"https://a.exemple.test/carrieres","mode":"html"}"""));

        var (_, source) = await Get();
        Assert.Equal(JsonValueKind.Null, source.GetProperty("robots").ValueKind);
        Assert.Equal(3, source.GetProperty("revision").GetInt32());
        Assert.Equal(0L, await _api.Scalar<long>("SELECT count(*) FROM job_source_robots"));
    }

    [Fact]
    public async Task UC119_R6_a_site_that_does_not_answer_is_not_activable()
    {
        await Ok(Put("access", $$"""{"listUrl":"{{ListUrl}}","mode":"html"}"""));
        _site.Status = HttpStatusCode.ServiceUnavailable;

        var (_, robots) = await Post("robots-check", null);

        Assert.Equal("unreachable", robots.GetProperty("verdict").GetString());
        var (_, source) = await Get();
        Assert.Contains("robots", source.GetProperty("missing").EnumerateArray().Select(m => m.GetString()));
    }

    [Fact]
    public async Task UC119_R6_without_a_contact_address_no_site_is_asked_and_the_rest_works()
    {
        await using var api = await Start(contact: "");
        var id = await Source(api, "b");
        await api.Put($"{Root}/sources/{id}/access", """{"version":1,"listUrl":"https://b.exemple.test/offres","mode":"html"}""");

        var (status, body) = await api.Post($"{Root}/sources/{id}/robots-check", null);
        var (read, _) = await api.Get($"{Root}/sources/{id}");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, status);
        Assert.Equal("JOB_SITE_READING_OFF", AdminApi.Code(body));
        Assert.Equal(HttpStatusCode.OK, read);
        Assert.Empty(_site.Requests);
    }

    [Fact]
    public async Task UC119_R7_a_forbidding_site_is_discarded_and_only_a_written_agreement_brings_it_back()
    {
        await Ok(Put("access", $$"""{"listUrl":"{{ListUrl}}","mode":"html"}"""));
        _site.Robots = "User-agent: *\nDisallow: /offres";
        await Post("robots-check", null);
        var (_, refused) = await Get();
        Assert.Equal("""["robots_forbidden"]""", refused.GetProperty("refusals").GetRawText());

        await Ok(Post("discard", """{"reason":"Le site refuse les robots"}"""));
        await Ok(Post("discard", """{"reason":"Le site refuse les robots"}"""));
        var (_, discarded) = await Get();
        var (withoutAgreement, _) = await Post("reopen", "{}");
        await Ok(Post("reopen", """{"writtenAgreement":"Accord écrit du 2 janvier"}"""));
        await Ok(Post("reopen", """{"writtenAgreement":"Accord écrit du 2 janvier"}"""));
        var (_, reopened) = await Get();

        Assert.Equal(("discarded", "Le site refuse les robots"), (discarded.GetProperty("step").GetString(), discarded.GetProperty("reason").GetString()));
        Assert.Equal(HttpStatusCode.BadRequest, withoutAgreement);
        Assert.Equal(("to_check", "Accord écrit du 2 janvier"), (reopened.GetProperty("step").GetString(), reopened.GetProperty("reason").GetString()));
        Assert.Equal(2L, await Journaled("job_source.step"));
        Assert.Equal(3L, await _api.Scalar<long>("SELECT count(*) FROM job_source_states"));
        Assert.Equal(3L, await _api.Scalar<long>("SELECT count(*) FROM job_source_completed_steps"));
    }

    [Theory]
    [InlineData("terms", """{"verdict":"silent","reviewerName":"Awa","reviewedOn":"2026-12-30"}""", """{"verdict":"forbidden","reviewerName":"Bo","reviewedOn":"2026-12-30"}""")]
    [InlineData("access", """{"listUrl":"https://a.exemple.test/a","mode":"html"}""", """{"listUrl":"https://a.exemple.test/b","mode":"html"}""")]
    public async Task UC119_R6_two_screens_opened_on_the_same_version_do_not_overwrite_each_other(string action, string first, string second)
    {
        var (_, opened) = await Get();
        var version = opened.GetProperty("version").GetInt32();

        await Ok(PutAt(version, action, first));
        var (status, body) = await PutAt(version, action, second);

        Assert.Equal((HttpStatusCode.Conflict, "CONCURRENCY_CONFLICT"), (status, AdminApi.Code(body)));
    }

    [Fact]
    public async Task UC119_R6_conditions_read_on_another_host_leave_no_line()
    {
        await Ok(Put("terms", """{"verdict":"silent","reviewerName":"Awa","reviewedOn":"2026-12-30"}"""));

        await Ok(Put("access", """{"listUrl":"https://ailleurs.exemple.test/offres","mode":"html"}"""));

        var (_, source) = await Get();
        Assert.Contains("terms", source.GetProperty("missing").EnumerateArray().Select(m => m.GetString()));
        Assert.Equal(0L, await _api.Scalar<long>("SELECT count(*) FROM job_source_terms"));
    }

    [Fact]
    public async Task UC119_R7_two_discards_at_once_apply_once()
    {
        var both = await Task.WhenAll(Post("discard", """{"reason":"Refus"}"""), Post("discard", """{"reason":"Refus"}"""));

        Assert.All(both, answer => Assert.Equal(HttpStatusCode.NoContent, answer.Status));
        Assert.Equal(1L, await Journaled("job_source.step"));
    }

    [Fact]
    public async Task UC119_R7_a_source_that_is_not_discarded_is_not_reopened()
    {
        await _api.Execute($"""
            INSERT INTO job_source_states (id, source_id, step, requested_at)
            VALUES ('0193d5a0-0000-7000-8000-0000000000f1', '{_id}', 'active', now() + interval '1 hour');
            INSERT INTO job_source_completed_steps (state_id, source_id, step, outcome, completed_at)
            VALUES ('0193d5a0-0000-7000-8000-0000000000f1', '{_id}', 'active', 'confirmed', now() + interval '1 hour')
            """);

        var (status, body) = await Post("reopen", """{"writtenAgreement":"Accord"}""");

        Assert.Equal(HttpStatusCode.Conflict, status);
        Assert.Equal("JOB_SOURCE_STEP_REFUSED", AdminApi.Code(body));
    }

    [Fact]
    public async Task UC119_R8_R9_conditions_that_ask_for_the_link_refuse_and_silent_ones_do_not()
    {
        await Ok(Put("terms", """{"verdict":"link_required","reviewerName":"Awa","reviewedOn":"2026-12-30"}"""));
        var (_, linked) = await Get();
        var (bare, refused) = await Put("terms", """{"verdict":"silent","reviewerName":"Awa","reviewedOn":"2026-12-30"}""");
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "JOB_SOURCE_REASON_REQUIRED"), (bare, AdminApi.Code(refused)));
        await Ok(Put("terms", """{"verdict":"silent","note":"Nouvelles conditions","reviewerName":"Awa","reviewedOn":"2026-12-30"}"""));
        var (_, silent) = await Get();

        Assert.Equal("""["terms_link_required"]""", linked.GetProperty("refusals").GetRawText());
        Assert.Equal("[]", silent.GetProperty("refusals").GetRawText());
        Assert.DoesNotContain("terms", silent.GetProperty("missing").EnumerateArray().Select(m => m.GetString()));
    }

    [Fact]
    public async Task UC119_R1_each_change_is_journaled_without_note_nor_request_body()
    {
        await Ok(Put("access", $$"""{"listUrl":"{{ListUrl}}","mode":"api","requestBody":"{\"jeton\":\"a-taire\"}"}"""));
        await Ok(Put("terms", """{"verdict":"allowed","note":"Note a-taire","reviewerName":"Awa","reviewedOn":"2026-12-30"}"""));
        _site.Robots = "# a-taire\nUser-agent: *\nDisallow:";
        await Post("robots-check", null);
        await Post("robots-check", null);

        var (_, journal) = await _api.Get("/api/v1/admin/audit-entries?action=job_source.changed");

        var entries = journal.GetProperty("entries").EnumerateArray().ToList();
        Assert.Equal(3, entries.Count);
        Assert.All(entries, e => Assert.Equal(_id.ToString(), e.GetProperty("targetId").GetString()));
        Assert.DoesNotContain("a-taire", journal.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"listUrl":"http://127.0.0.1/offres","mode":"html"}""", HttpStatusCode.UnprocessableEntity, "JOB_SOURCE_LINK_INVALID")]
    [InlineData("""{"listUrl":"https://a.exemple.test:6379/","mode":"html"}""", HttpStatusCode.UnprocessableEntity, "JOB_SOURCE_LINK_INVALID")]
    [InlineData("""{"listUrl":null,"mode":"pdf"}""", HttpStatusCode.BadRequest, null)]
    [InlineData("""{"mode":"html"}""", HttpStatusCode.BadRequest, null)]
    [InlineData("""{"listUrl":null,"mode":null,"step":"active"}""", HttpStatusCode.BadRequest, null)]
    public async Task UC119_R6_an_access_that_cannot_be_read_is_refused(string json, HttpStatusCode expected, string? code)
    {
        var (status, body) = await Put("access", json);

        Assert.Equal(expected, status);
        Assert.Equal(code, AdminApi.Code(body));
    }

    [Theory]
    [InlineData("PUT", "terms", """{"version":1,"verdict":"maybe","reviewerName":"Awa","reviewedOn":"2026-12-30"}""", HttpStatusCode.BadRequest)]
    [InlineData("PUT", "terms", """{"version":1,"verdict":"silent","reviewedOn":"2026-12-30"}""", HttpStatusCode.BadRequest)]
    [InlineData("PUT", "terms", """{"version":1,"verdict":"silent","reviewerName":"Awa","reviewedOn":"2999-01-01"}""", HttpStatusCode.UnprocessableEntity)]
    [InlineData("POST", "discard", """{"reason":""}""", HttpStatusCode.BadRequest)]
    [InlineData("POST", "robots-check", null, HttpStatusCode.UnprocessableEntity)]
    public async Task UC119_R6_R7_an_incomplete_gesture_is_refused(string method, string action, string? json, HttpStatusCode expected)
    {
        var (status, _) = await _api.Send(new HttpMethod(method), $"{Root}/sources/{_id}/{action}", json);

        Assert.Equal(expected, status);
    }

    [Theory]
    [InlineData("GET", "", null)]
    [InlineData("PUT", "/access", """{"version":1,"listUrl":null,"mode":null}""")]
    [InlineData("PUT", "/terms", """{"version":1,"verdict":"silent","reviewerName":"Awa","reviewedOn":"2026-12-30"}""")]
    [InlineData("POST", "/robots-check", null)]
    [InlineData("POST", "/discard", """{"reason":"x"}""")]
    [InlineData("POST", "/reopen", """{"writtenAgreement":"x"}""")]
    public async Task UC119_R1_only_an_admin_finds_a_source_and_an_unknown_one_is_not_found(string method, string action, string? json)
    {
        var path = $"{Root}/sources/{_id}{action}";

        var candidate = await _api.Send(new HttpMethod(method), path, json, Candidate);
        var visitor = await _api.Send(new HttpMethod(method), path, json, Guid.Empty);
        var unknown = await _api.Send(new HttpMethod(method), $"{Root}/sources/{Candidate}{action}", json);

        Assert.Equal(HttpStatusCode.NotFound, candidate.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, visitor.Status);
        Assert.Equal((HttpStatusCode.NotFound, "JOB_SOURCE_NOT_FOUND"), (unknown.Status, AdminApi.Code(unknown.Body)));
    }

    [Fact]
    public async Task UC119_the_reading_of_a_source_goes_through_the_indexes()
    {
        await Get();
        var (sql, parameter) = Assert.Single(_sql.Queries, q => q.Sql.Contains("job_source_terms t", StringComparison.Ordinal));

        await using var connection = new NpgsqlConnection(_api.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand($"SET enable_seqscan = off; EXPLAIN {sql}", connection);
        command.Parameters.Add(new NpgsqlParameter(parameter, _id));
        var plan = new StringBuilder();
        await using (var reader = await command.ExecuteReaderAsync(Ct))
        {
            while (await reader.ReadAsync(Ct))
            {
                plan.AppendLine(reader.GetString(0));
            }
        }

        TestContext.Current.TestOutputHelper!.WriteLine(plan.ToString());
        foreach (var index in new[]
                 {
                     "pk_job_sources", "pk_job_source_accesses", "ix_job_source_completed_steps_source", "pk_job_source_states",
                     "pk_job_source_robots", "pk_job_source_terms",
                 })
        {
            Assert.Contains(index, plan.ToString(), StringComparison.Ordinal);
        }

        Assert.DoesNotContain("Seq Scan", plan.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_demonstration_has_a_source_in_each_useful_state_even_run_twice()
    {
        using var output = new StringWriter();
        Assert.Equal(0, await OperatorCommands.Run(_api.Factory.Services, ["catalog", "seed-demo"], output, Ct));
        Assert.Equal(0, await OperatorCommands.Run(_api.Factory.Services, ["catalog", "seed-demo"], output, Ct));

        Assert.Equal(2L, await _api.Scalar<long>("SELECT count(*) FROM job_source_robots WHERE verdict = 'allowed' AND checked_url LIKE '%sawa%' OR checked_url LIKE '%mboa%'"));
        Assert.Equal(1L, await _api.Scalar<long>("SELECT count(*) FROM job_source_robots WHERE verdict = 'forbidden'"));
        // Le second « silent » est posé avec l'essai de Rive-Sud Emplois.
        Assert.Equal(2L, await _api.Scalar<long>("SELECT count(*) FROM job_source_terms WHERE verdict = 'silent'"));
        Assert.Equal(1L, await _api.Scalar<long>("SELECT count(*) FROM job_source_terms WHERE verdict = 'link_required'"));
        Assert.Equal(1L, await _api.Scalar<long>("SELECT count(*) FROM job_source_completed_steps WHERE step = 'discarded'"));
    }

    private async Task<AdminApi> Start(string contact) => await AdminApi.Start(
        postgres,
        services =>
        {
            services.AddSingleton<IProviderUsage>(new SilentProvider());
            services.ConfigureDbContext<CvIaDbContext>(options => options.AddInterceptors(_sql));
            services.AddHttpClient("public-web").ConfigurePrimaryHttpMessageHandler(() => _site);
        },
        new Dictionary<string, string> { ["JobCatalog:Contact"] = contact });

    private static async Task<Guid> Source(AdminApi api, string host)
    {
        await api.Execute($"""
            INSERT INTO job_sources (id, country_code, name, category, site_url, site_key, version)
            VALUES (gen_random_uuid(), 'CM', '{host}', '', 'https://{host}.exemple.test/', '{host}.exemple.test', 1);
            INSERT INTO job_source_accesses (source_id, revision)
            SELECT id, 1 FROM job_sources WHERE name = '{host}';
            INSERT INTO job_source_states (id, source_id, step, requested_at)
            SELECT gen_random_uuid(), id, 'to_check', now() FROM job_sources WHERE name = '{host}';
            INSERT INTO job_source_completed_steps (state_id, source_id, step, outcome, completed_at)
            SELECT id, source_id, step, 'confirmed', requested_at FROM job_source_states
            WHERE source_id = (SELECT id FROM job_sources WHERE name = '{host}')
            """);
        return await api.Scalar<Guid>($"SELECT id FROM job_sources WHERE name = '{host}'");
    }

    private Task<(HttpStatusCode Status, JsonElement Body)> Get() => _api.Get($"{Root}/sources/{_id}");

    // La version lue juste avant, comme l'écran.
    private async Task<(HttpStatusCode Status, JsonElement Body)> Put(string action, string json)
    {
        var (_, source) = await Get();
        return await PutAt(source.GetProperty("version").GetInt32(), action, json);
    }

    private Task<(HttpStatusCode Status, JsonElement Body)> PutAt(int version, string action, string json) =>
        _api.Put($"{Root}/sources/{_id}/{action}", $$"""{"version":{{version}},{{json[1..]}}""");

    private Task<(HttpStatusCode Status, JsonElement Body)> Post(string action, string? json) => _api.Post($"{Root}/sources/{_id}/{action}", json);

    private static async Task Ok(Task<(HttpStatusCode Status, JsonElement Body)> gesture)
    {
        var (status, body) = await gesture;
        Assert.True(status == HttpStatusCode.NoContent, $"{status} {(body.ValueKind == JsonValueKind.Undefined ? "" : body.ToString())}");
    }

    private Task<long> Journaled(string action) =>
        _api.Scalar<long>($"SELECT count(*) FROM admin_audit_entries WHERE action = '{action}'");

    private sealed class FakeSite : HttpMessageHandler
    {
        public List<string> Requests { get; } = [];

        public string Robots { get; set; } = "";

        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add($"{request.RequestUri!.AbsoluteUri} {request.Headers.UserAgent}");
            return Task.FromResult(new HttpResponseMessage(Status) { Content = new StringContent(Robots) });
        }
    }

    private sealed class SqlCapture : DbCommandInterceptor
    {
        public List<(string Sql, string Parameter)> Queries { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.Parameters.Count == 1)
            {
                Queries.Add((command.CommandText, command.Parameters[0].ParameterName));
            }

            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private sealed class SilentProvider : IProviderUsage
    {
        public ProviderAllowance? Allowance => ProviderAllowance.Of(5m, 0.15m);

        public Task<ProviderUsage?> Read(CancellationToken cancellationToken) => Task.FromResult<ProviderUsage?>(null);
    }
}