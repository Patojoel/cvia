using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using CvIa.Api.Shared.Operator;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.Infrastructure.JobCatalog.Files;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using static CvIa.IntegrationTests.JobCatalog.SourceListFiles;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-119 R1 à R5 en E2E : importer la liste d'un pays, la voir, et ce qui la fait refuser.</summary>
public sealed class AdminJobCatalogTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Root = "/api/v1/admin/job-catalog";
    private static readonly Guid Candidate = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");

    private AdminApi _api = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        // Sans lui, la tâche de fond lirait un budget scénarisé à un moment que le test ne choisit pas.
        _api = await AdminApi.Start(postgres, services => services.AddSingleton<IProviderUsage>(new SilentProvider()));
        await _api.AddUser(Candidate, "+237699000000");
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC119_R2_the_list_of_Cameroon_is_imported_once_confirmed_and_shown_to_check()
    {
        var unsaid = await Import("CM", Real(Cameroon));
        var (status, body) = await Import("CM", Real(Cameroon), isCountryConfirmed: true);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, unsaid.Status);
        Assert.Equal("JOB_SOURCE_LIST_COUNTRY_UNSAID", AdminApi.Code(unsaid.Body));
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(16, body.GetProperty("withoutAddress").GetInt32());
        Assert.Equal(100, Sum(body));

        var (_, page) = await _api.Get($"{Root}/countries/CM/sources");
        Assert.Equal(body.GetProperty("added").GetInt32(), page.GetProperty("counts").GetProperty("toCheck").GetInt32());
        var first = page.GetProperty("sources")[0];
        Assert.Equal("to_check", first.GetProperty("step").GetString());
        Assert.StartsWith("http", first.GetProperty("siteUrl").GetString(), StringComparison.Ordinal);
        Assert.Equal(JsonValueKind.Null, first.GetProperty("mode").ValueKind);
        Assert.Equal(JsonValueKind.Null, first.GetProperty("reason").ValueKind);
    }

    [Fact]
    public async Task UC119_S1_the_list_of_Senegal_imported_for_Cameroon_changes_nothing()
    {
        var (status, body) = await Import("CM", Real(Senegal), isCountryConfirmed: true);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        Assert.Equal("JOB_SOURCE_LIST_WRONG_COUNTRY", AdminApi.Code(body));
        Assert.Equal(0L, await _api.Scalar<long>("SELECT count(*) FROM job_sources"));
        Assert.Equal(0L, await Journaled());
    }

    [Fact]
    public async Task UC119_S2_R4_importing_again_keeps_an_active_source_active_and_adds_the_four_new_ones_to_check()
    {
        await Import("CM", List("CM", "a", "b"));
        await Activate("https://a.exemple.test/");

        var (_, again) = await Import("CM", List("CM", "a", "b", "c", "d", "e", "f"));

        Assert.Equal((4, 2, 0), Numbers(again));
        var (_, page) = await _api.Get($"{Root}/countries/CM/sources");
        Assert.Equal(1, page.GetProperty("counts").GetProperty("active").GetInt32());
        Assert.Equal(5, page.GetProperty("counts").GetProperty("toCheck").GetInt32());
        var active = await _api.Get($"{Root}/countries/CM/sources?step=active");
        Assert.Equal("a", Assert.Single(active.Body.GetProperty("sources").EnumerateArray()).GetProperty("name").GetString());
    }

    [Fact]
    public async Task UC119_R1_an_import_is_journaled_with_the_country_and_three_numbers_only()
    {
        await Import("GA", List("GA", "a"));

        var (_, journal) = await _api.Get("/api/v1/admin/audit-entries?action=job_sources.imported");

        var entry = Assert.Single(journal.GetProperty("entries").EnumerateArray());
        Assert.Equal("GA", entry.GetProperty("targetId").GetString());
        Assert.Equal(AdminApi.AdminId, entry.GetProperty("actorId").GetGuid());
        Assert.Equal(
            ["added=1", "known=0", "withoutAddress=0"],
            entry.GetProperty("changes").EnumerateArray()
                .Select(c => $"{c.GetProperty("field").GetString()}={c.GetProperty("after").GetString()}")
                .Order(StringComparer.Ordinal));
        Assert.DoesNotContain("exemple.test", journal.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("00_index_pays.xlsx")]
    [InlineData(null)]
    public async Task UC119_R2_a_file_that_is_not_a_list_is_refused_and_nothing_is_written(string? real)
    {
        var (status, body) = await Import("CM", real is null ? "nom;adresse"u8.ToArray() : Real(real), isCountryConfirmed: true);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, status);
        Assert.Equal("JOB_SOURCE_LIST_INVALID", AdminApi.Code(body));
        Assert.Equal(0L, await _api.Scalar<long>("SELECT count(*) FROM job_sources"));
    }

    [Fact]
    public async Task UC119_R2_a_missing_file_is_refused_and_a_file_over_five_megabytes_is_too_large()
    {
        var missing = await Upload("CM", file: null, isCountryConfirmed: true);
        var justOver = await Import("CM", new byte[(5 * 1024 * 1024) + 1]);
        var farOver = await Import("CM", new byte[6 * 1024 * 1024]);

        Assert.Equal("JOB_SOURCE_LIST_INVALID", AdminApi.Code(missing.Body));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, justOver.Status);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, farOver.Status);
        Assert.Equal("JOB_SOURCE_LIST_TOO_LARGE", AdminApi.Code(farOver.Body));
    }

    [Fact]
    public async Task UC119_the_sources_come_page_by_page_and_by_name()
    {
        await Import("CM", List("CM", [.. Enumerable.Range(1, 60).Select(i => $"s{i:D2}")]));

        var (_, first) = await _api.Get($"{Root}/countries/CM/sources?size=50");
        var (_, second) = await _api.Get($"{Root}/countries/CM/sources?size=50&page=2");

        Assert.Equal(50, first.GetProperty("sources").GetArrayLength());
        Assert.Equal("s01", first.GetProperty("sources")[0].GetProperty("name").GetString());
        Assert.Equal(10, second.GetProperty("sources").GetArrayLength());
        Assert.Equal("s51", second.GetProperty("sources")[0].GetProperty("name").GetString());
        Assert.Equal(60, second.GetProperty("total").GetInt32());
        Assert.Equal(60, second.GetProperty("counts").GetProperty("toCheck").GetInt32());
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?size=0")]
    [InlineData("?size=51")]
    public async Task UC119_a_page_that_is_not_understood_is_refused(string query) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _api.Get($"{Root}/countries/CM/sources{query}")).Status);

    [Fact]
    public async Task UC119_an_unknown_step_is_refused_and_a_country_without_sources_is_empty()
    {
        var unknown = await _api.Get($"{Root}/countries/CM/sources?step=verified");
        var (status, empty) = await _api.Get($"{Root}/countries/GA/sources");

        Assert.Equal(HttpStatusCode.BadRequest, unknown.Status);
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(0, empty.GetProperty("sources").GetArrayLength());
    }

    [Fact]
    public async Task UC119_the_overview_lists_the_prepared_countries_in_order_and_an_unknown_budget_is_empty()
    {
        await Import("SN", Real(Senegal));
        await Import("GA", List("GA", "a"));

        var (status, body) = await _api.Get($"{Root}/overview");

        Assert.Equal(HttpStatusCode.OK, status);
        var countries = body.GetProperty("countries").EnumerateArray().ToList();
        Assert.Equal(["CM", "CA", "CI", "SN", "GA"], countries.Select(c => c.GetProperty("countryCode").GetString()));
        Assert.Equal([1, 2, 3, 4, 5], countries.Select(c => c.GetProperty("position").GetInt32()));
        Assert.Equal(0, countries[0].GetProperty("sources").GetProperty("toCheck").GetInt32());
        Assert.InRange(countries[3].GetProperty("sources").GetProperty("toCheck").GetInt32(), 80, 84);
        Assert.Equal(JsonValueKind.Null, countries[0].GetProperty("readySince").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("apify").ValueKind);
    }

    [Fact]
    public async Task UC119_the_overview_shows_the_budget_once_it_has_been_read()
    {
        await _api.Execute("""
            INSERT INTO provider_budgets (provider, limit_usd_micros, used_usd_micros, renews_at, read_at)
            VALUES ('apify', 29000000, 1200000, now() + interval '10 days', now())
            """);

        var (_, body) = await _api.Get($"{Root}/overview");

        var apify = body.GetProperty("apify");
        Assert.Equal(5m, apify.GetProperty("limitUsd").GetDecimal());
        Assert.Equal(1.2m, apify.GetProperty("usedUsd").GetDecimal());
        Assert.Equal(3.8m, apify.GetProperty("remainingUsd").GetDecimal());
        Assert.NotEqual(JsonValueKind.Null, apify.GetProperty("renewsAt").ValueKind);
        Assert.NotEqual(JsonValueKind.Null, apify.GetProperty("readAt").ValueKind);
    }

    [Theory]
    [InlineData("GET", "/overview")]
    [InlineData("GET", "/countries/CM/sources")]
    [InlineData("POST", "/countries/CM/imports")]
    public async Task UC119_R1_a_candidate_finds_nothing_and_a_visitor_is_asked_to_sign_in(string method, string path)
    {
        var candidate = await _api.Send(new HttpMethod(method), Root + path, null, Candidate);
        var visitor = await _api.Send(new HttpMethod(method), Root + path, null, Guid.Empty);

        Assert.Equal(HttpStatusCode.NotFound, candidate.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, visitor.Status);
    }

    [Fact]
    public async Task The_operator_adds_the_demonstration_sources_once_and_never_in_production()
    {
        using var output = new StringWriter();
        Assert.Equal(0, await OperatorCommands.Run(_api.Factory.Services, ["catalog", "seed-demo"], output, Ct));
        Assert.Equal(0, await OperatorCommands.Run(_api.Factory.Services, ["catalog", "seed-demo"], output, Ct));
        Assert.Equal(8L, await _api.Scalar<long>("SELECT count(*) FROM job_sources"));

        using var production = new ServiceCollection().AddSingleton<IHostEnvironment>(new ProductionEnvironment()).BuildServiceProvider();
        using var refused = new StringWriter();

        Assert.Equal(1, await OperatorCommands.Run(production, ["catalog", "seed-demo"], refused, Ct));
        Assert.Equal("not_in_production", refused.ToString().Trim());
    }

    [Fact]
    public async Task UC119_R3_a_name_that_cannot_be_written_is_counted_as_without_address_not_a_failure()
    {
        var list = Workbook(Sheet(
            Header,
            ["a", "", "https://a.exemple.test", "CM"],
            ["b", "", "https://b\uFF0F.exemple.test", "CM"]));

        var (status, body) = await Import("CM", list);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal((1, 0, 1), Numbers(body));
    }

    [Fact]
    public async Task UC119_R2_a_second_import_at_the_same_time_waits_its_turn()
    {
        using var held = new HeldListFile(new SourceListFile());
        await _api.DisposeAsync();
        _api = await AdminApi.Start(postgres, services => services
            .AddSingleton<IProviderUsage>(new SilentProvider())
            .AddSingleton<ISourceListFile>(held));
        var running = Import("CM", List("CM", "a"));
        await held.IsReading.Task.WaitAsync(TimeSpan.FromSeconds(30), Ct);

        var second = await Import("CM", List("CM", "b"));
        held.Finish();
        var done = await running;

        Assert.Equal(HttpStatusCode.TooManyRequests, second.Status);
        Assert.Equal("TOO_MANY_REQUESTS", AdminApi.Code(second.Body));
        Assert.Equal(HttpStatusCode.OK, done.Status);
        Assert.Equal(HttpStatusCode.OK, (await Import("CM", List("CM", "b"))).Status);
    }

    private static (int Added, int Known, int WithoutAddress) Numbers(JsonElement import) => (
        import.GetProperty("added").GetInt32(), import.GetProperty("known").GetInt32(), import.GetProperty("withoutAddress").GetInt32());

    private static int Sum(JsonElement import) => Numbers(import) is var (added, known, without) ? added + known + without : 0;

    private static byte[] List(string country, params string[] hosts) =>
        Workbook(Sheet([Header, .. hosts.Select(host => new[] { host, "Démo", $"https://{host}.exemple.test", country })]));

    private Task<long> Journaled() =>
        _api.Scalar<long>("SELECT count(*) FROM admin_audit_entries WHERE action = 'job_sources.imported'");

    // Aucune route n'active encore : l'étape est posée comme la base la gardera.
    private Task Activate(string siteUrl) => _api.Execute($"""
        WITH s AS (SELECT id FROM job_sources WHERE site_url = '{siteUrl}'),
        requested AS (
            INSERT INTO job_source_states (id, source_id, step, requested_at)
            SELECT gen_random_uuid(), s.id, 'active', now() + interval '1 hour' FROM s
            RETURNING id, source_id, step, requested_at)
        INSERT INTO job_source_completed_steps (state_id, source_id, step, outcome, completed_at)
        SELECT id, source_id, step, 'confirmed', requested_at FROM requested
        """);

    private Task<(HttpStatusCode Status, JsonElement Body)> Import(string country, byte[] file, bool isCountryConfirmed = false) =>
        Upload(country, file, isCountryConfirmed);

    private async Task<(HttpStatusCode Status, JsonElement Body)> Upload(string country, byte[]? file, bool isCountryConfirmed)
    {
        using var client = _api.Factory.CreateClient();
        using var form = new MultipartFormDataContent { { new StringContent(isCountryConfirmed ? "true" : "false"), "isCountryConfirmed" } };
        if (file is not null)
        {
            form.Add(new ByteArrayContent(file), "file", "liste");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{Root}/countries/{country}/imports") { Content = form };
        request.Headers.Add("X-CvIa-Request", "1");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", CvIaApiFactory.CreateToken(AdminApi.AdminId));

        using var response = await client.SendAsync(request, Ct);
        var text = await response.Content.ReadAsStringAsync(Ct);
        using var document = JsonDocument.Parse(text);
        return (response.StatusCode, document.RootElement.Clone());
    }

    /// <summary>La vraie lecture, mais la première attend : la route reste occupée le temps du second envoi.</summary>
    private sealed class HeldListFile(ISourceListFile real) : ISourceListFile, IDisposable
    {
        private readonly ManualResetEventSlim _finish = new();
        private int _reads;

        public TaskCompletionSource IsReading { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public IReadOnlyList<SourceListRow> Read(byte[] content)
        {
            if (Interlocked.Increment(ref _reads) == 1)
            {
                IsReading.TrySetResult();
                _finish.Wait(TimeSpan.FromSeconds(60));
            }

            return real.Read(content);
        }

        public void Finish() => _finish.Set();

        public void Dispose() => _finish.Dispose();
    }

    private sealed class SilentProvider : IProviderUsage
    {
        public ProviderAllowance? Allowance => ProviderAllowance.Of(5m, 0.15m);

        public Task<ProviderUsage?> Read(CancellationToken cancellationToken) => Task.FromResult<ProviderUsage?>(null);
    }

    private sealed class ProductionEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Production";
        public string ApplicationName { get; set; } = "CvIa.Api";
        public string ContentRootPath { get; set; } = "";
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}