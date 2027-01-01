using System.Data.Common;
using System.Net;
using System.Text;
using System.Text.Json;

using CvIa.Api.Shared.Operator;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobCatalog;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Npgsql;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-119 R10 à R13 en E2E : essayer une source, l'activer, l'arrêter. Le site est simulé, l'assistant est scripté.</summary>
public sealed class AdminJobSourceTrialTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Root = "/api/v1/admin/job-catalog";
    private const string Host = "https://a.essai.test";
    private static readonly Guid Candidate = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");

    private readonly Site _site = new();
    private readonly SqlCapture _sql = new();
    private AdminApi _api = null!;
    private Guid _id;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly CapturedLogs _logs = new();

    public ValueTask InitializeAsync() => Start();

    private async ValueTask Start(Action<IServiceCollection>? replace = null, params (string Key, string Value)[] settings)
    {
        var all = new Dictionary<string, string>
        {
            ["JobCatalog:Contact"] = "lecture@cvia.test",
            ["JobCatalog:DefaultDelaySeconds"] = "0",
        };
        foreach (var (key, value) in settings)
        {
            all[key] = value;
        }

        _api = await AdminApi.Start(
            postgres,
            services =>
            {
                services.ConfigureDbContext<CvIaDbContext>(options => options.AddInterceptors(_sql));
                services.AddHttpClient("public-web").ConfigurePrimaryHttpMessageHandler(() => _site);
                replace?.Invoke(services);
            },
            all);
        await _api.AddUser(Candidate, "+237699000000");
        _id = await CheckedSource("a");

        _site.Pages["/offres"] = Links(1, 2, 3, 4, 5, 6);
        _site.Pages["/job/1"] = """
            <html><head><script type="application/ld+json">{"@type":"JobPosting","title":"Comptable","hiringOrganization":{"name":"Sawa"},
            "datePosted":"2026-12-20"}</script></head><body><h1>Comptable</h1><p>Sawa</p><p>Aucun frais.</p>
            <p>Écrivez à rh@sawa.cm ou au +237 699 00 11 22</p></body></html>
            """;
        _site.Pages["/job/2"] = """
            <html><body><h1>Vendeuse</h1><p>Offre d'emploi</p><p>Contrat : CDI</p><p style="display:none">Lieu : Yaoundé</p></body></html>
            """;
        _site.Pages["/job/3"] = "<html><body><h1>Chauffeur</h1><p>Poste à pourvoir. 15 000 FCFA de frais de dossier.</p></body></html>";
        _site.Pages["/job/4"] = """
            <html><head><script type="application/ld+json">{"@type":"JobPosting","title":"Directeur général"}</script></head>
            <body><h1>Gardien</h1><p>Offre d'emploi</p></body></html>
            """;
        _site.Pages["/job/5"] = "<html><body><p>Nos horaires</p></body></html>";
    }

    public async ValueTask DisposeAsync()
    {
        await _api.DisposeAsync();
        _site.Dispose();
    }

    [Fact]
    public async Task UC119_R10_a_trial_reads_five_postings_at_most_and_shows_what_would_be_kept()
    {
        var (status, asked) = await Trial("essai-1");
        var (_, running) = await Get();
        await RunJobs();
        var (_, source) = await Get();
        var trial = source.GetProperty("lastTrial");

        Assert.Equal(HttpStatusCode.Accepted, status);
        Assert.Equal("running", running.GetProperty("lastTrial").GetProperty("state").GetString());
        Assert.Equal(asked.GetProperty("jobId").GetGuid(), trial.GetProperty("jobId").GetGuid());
        Assert.Equal(("done", 6, 3), (trial.GetProperty("state").GetString(), trial.GetProperty("linksFound").GetInt32(),
            trial.GetProperty("readCount").GetInt32()));
        var postings = trial.GetProperty("postings").EnumerateArray().ToList();
        Assert.Equal(["Comptable", "Vendeuse", "Gardien"], postings.Select(p => p.GetProperty("title").GetString()));
        Assert.Equal(("2026-12-20", true, false), (postings[0].GetProperty("postedOn").GetString(),
            postings[0].GetProperty("hasContact").GetBoolean(), postings[0].GetProperty("readByAi").GetBoolean()));
        Assert.Equal(("cdi", "", true), (postings[1].GetProperty("contractType").GetString(),
            postings[1].GetProperty("location").GetString(), postings[1].GetProperty("readByAi").GetBoolean()));
        Assert.Equal(
            [$"{Host}/job/3 money", $"{Host}/job/5 not_an_offer"],
            trial.GetProperty("refused").EnumerateArray().Select(r => $"{r.GetProperty("url").GetString()} {r.GetProperty("reason").GetString()}"));
        Assert.DoesNotContain("/job/6", _site.Paths);
        Assert.DoesNotContain("rh@sawa.cm", source.ToString(), StringComparison.Ordinal);
        Assert.DoesNotContain("699 00 11 22", source.ToString(), StringComparison.Ordinal);
        Assert.Equal("[]", source.GetProperty("missing").GetRawText());

        // L'IA ne lit que les pages sans bloc fiable : 2, 4 et 5. Appels sans compte, au pays de la source.
        Assert.Equal(3L, await _api.Scalar<long>(
            "SELECT count(*) FROM ai_calls WHERE action = 'posting.read' AND user_id IS NULL AND country_code = 'CM'"));
        Assert.True(trial.GetProperty("costUsdMicros").GetInt64() > 0);
        Assert.Equal(0L, await _api.Scalar<long>("SELECT count(*) FROM credit_reservations"));
    }

    [Fact]
    public async Task UC119_R10_the_same_key_gives_the_same_trial_and_only_one_runs_per_source()
    {
        var (_, first) = await Trial("essai-1");
        var (again, second) = await Trial("essai-1");
        var (busy, body) = await Trial("essai-2");
        var (reused, other) = await Trial("essai-1", await CheckedSource("b"));
        var (withoutKey, missing) = await _api.Post($"{Root}/sources/{_id}/trials", null);

        Assert.Equal((HttpStatusCode.Accepted, first.GetProperty("jobId").GetGuid()), (again, second.GetProperty("jobId").GetGuid()));
        Assert.Equal((HttpStatusCode.Conflict, "JOB_SOURCE_TRIAL_RUNNING"), (busy, AdminApi.Code(body)));
        Assert.Equal((HttpStatusCode.Conflict, "IDEMPOTENCY_KEY_REUSED"), (reused, AdminApi.Code(other)));
        Assert.Equal((HttpStatusCode.BadRequest, "IDEMPOTENCY_KEY_REQUIRED"), (withoutKey, AdminApi.Code(missing)));
        Assert.Equal(1L, await _api.Scalar<long>("SELECT count(*) FROM job_source_trials"));
    }

    [Fact]
    public async Task UC119_R10_two_trials_asked_at_once_give_one()
    {
        var both = await Task.WhenAll(Trial("essai-1"), Trial("essai-2"));

        Assert.Equal([HttpStatusCode.Accepted, HttpStatusCode.Conflict], both.Select(a => a.Status).Order());
        Assert.Equal(1L, await _api.Scalar<long>("SELECT count(*) FROM job_source_trials"));
    }

    [Fact]
    public async Task UC119_R11_a_source_is_activated_after_a_successful_trial_only_and_loses_it_with_another_address()
    {
        var (early, notReady) = await Post("activate");
        await Trial("essai-1");
        await RunJobs();
        var both = await Task.WhenAll(Post("activate"), Post("activate"));
        var (_, active) = await Get();

        await Change($"{Host}/carrieres");
        var (_, moved) = await Get();
        var (after, again) = await Post("activate");

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "JOB_SOURCE_NOT_READY"), (early, AdminApi.Code(notReady)));
        Assert.All(both, answer => Assert.Equal(HttpStatusCode.NoContent, answer.Status));
        Assert.Equal("active", active.GetProperty("step").GetString());
        Assert.Equal("to_check", moved.GetProperty("step").GetString());
        Assert.Contains("trial", moved.GetProperty("missing").EnumerateArray().Select(m => m.GetString()));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "JOB_SOURCE_NOT_READY"), (after, AdminApi.Code(again)));
        Assert.Equal(1L, await _api.Scalar<long>("SELECT count(*) FROM job_source_completed_steps WHERE step = 'active'"));
    }

    [Fact]
    public async Task UC119_R13_an_active_source_is_stopped()
    {
        var (never, body) = await Post("stop", "{}");
        await Trial("essai-1");
        await RunJobs();
        await Post("activate");

        var (stopped, _) = await Post("stop", """{"reason":"Le site a changé"}""");
        var (_, source) = await Get();

        Assert.Equal((HttpStatusCode.Conflict, "JOB_SOURCE_STEP_REFUSED"), (never, AdminApi.Code(body)));
        Assert.Equal(HttpStatusCode.NoContent, stopped);
        Assert.Equal(("stopped", "Le site a changé"), (source.GetProperty("step").GetString(), source.GetProperty("reason").GetString()));
    }

    [Fact]
    public async Task UC119_R10_a_trial_that_reads_nothing_does_not_allow_activation()
    {
        _site.Pages["/offres"] = "<html><body>Rien</body></html>";
        await Trial("essai-1");
        await RunJobs();

        var (_, source) = await Get();
        var (status, body) = await Post("activate");

        Assert.Equal(("done", 0), (source.GetProperty("lastTrial").GetProperty("state").GetString(),
            source.GetProperty("lastTrial").GetProperty("readCount").GetInt32()));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "JOB_SOURCE_NOT_READY"), (status, AdminApi.Code(body)));
    }

    [Fact]
    public async Task UC119_R10_an_address_changed_before_the_trial_runs_stops_it_without_reading_the_site()
    {
        await Trial("essai-1");
        await Change($"{Host}/carrieres");

        await RunJobs();

        var (_, source) = await Get();
        Assert.Equal(("failed", "JOB_SOURCE_READING_REFUSED"), (source.GetProperty("lastTrial").GetProperty("state").GetString(),
            source.GetProperty("lastTrial").GetProperty("errorCode").GetString()));
        Assert.Empty(_site.Paths);
    }

    [Fact]
    public async Task UC119_R10_a_source_discarded_during_the_trial_is_read_no_more()
    {
        _site.OnRequest = async (path, _) =>
        {
            if (path == "/offres")
            {
                await _api.Post($"{Root}/sources/{_id}/discard", """{"reason":"Refus"}""");
            }
        };
        await Trial("essai-1");

        await RunJobs();

        var (_, source) = await Get();
        Assert.Equal("failed", source.GetProperty("lastTrial").GetProperty("state").GetString());
        Assert.Equal("discarded", source.GetProperty("step").GetString());
        Assert.DoesNotContain("/job/1", _site.Paths);
    }

    [Fact]
    public async Task UC119_R10_a_page_forbidden_by_robots_is_not_asked_and_the_others_are_read()
    {
        _site.Pages["/robots.txt"] = "User-agent: *\nDisallow: /job/1";
        await Trial("essai-1");

        await RunJobs();

        var trial = (await Get()).Item2.GetProperty("lastTrial");
        Assert.Equal("robots_forbidden", trial.GetProperty("refused")[0].GetProperty("reason").GetString());
        Assert.NotEqual(0, trial.GetProperty("postings").GetArrayLength());
        Assert.DoesNotContain("/job/1", _site.Paths);
    }

    [Fact]
    public async Task UC119_R10_terms_refused_during_the_trial_stop_it()
    {
        _site.OnRequest = async (path, _) =>
        {
            if (path == "/offres")
            {
                var version = (await Get()).Item2.GetProperty("version").GetInt32();
                var (status, _) = await _api.Put($"{Root}/sources/{_id}/terms",
                    $$"""{"version":{{version}},"verdict":"forbidden","note":"Vu","reviewerName":"Awa","reviewedOn":"2026-12-30"}""");
                Assert.Equal(HttpStatusCode.NoContent, status);
            }
        };
        await Trial("essai-1");

        await RunJobs();

        var (_, source) = await Get();
        Assert.Equal("JOB_SOURCE_READING_REFUSED", source.GetProperty("lastTrial").GetProperty("errorCode").GetString());
        Assert.DoesNotContain("/job/1", _site.Paths);
    }

    [Fact]
    public async Task UC119_R11_a_list_now_forbidden_by_robots_is_noted_on_the_source()
    {
        await Trial("essai-1");
        await RunJobs();
        await Post("activate");
        await Trial("essai-2");
        _site.Pages["/robots.txt"] = "User-agent: *\nDisallow: /offres";

        await RunJobs();

        var (_, source) = await Get();
        Assert.Equal("robots_forbidden", source.GetProperty("lastTrial").GetProperty("failure").GetString());
        Assert.Equal("""["robots_forbidden"]""", source.GetProperty("refusals").GetRawText());
        Assert.Equal("to_check", source.GetProperty("step").GetString());
    }

    [Theory]
    [InlineData("trials")]
    [InlineData("activate")]
    [InlineData("stop")]
    public async Task UC119_R1_only_an_admin_tries_activates_or_stops(string action)
    {
        var path = $"{Root}/sources/{_id}/{action}";
        var json = action == "stop" ? "{}" : null;

        var candidate = await _api.Send(HttpMethod.Post, path, json, Candidate, "essai-1");
        var visitor = await _api.Send(HttpMethod.Post, path, json, Guid.Empty, "essai-1");
        var unknown = await _api.Send(HttpMethod.Post, $"{Root}/sources/{Candidate}/{action}", json, idempotencyKey: "essai-1");

        Assert.Equal(HttpStatusCode.NotFound, candidate.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, visitor.Status);
        Assert.Equal((HttpStatusCode.NotFound, "JOB_SOURCE_NOT_FOUND"), (unknown.Status, AdminApi.Code(unknown.Body)));
    }

    [Fact]
    public async Task UC119_the_last_trial_and_the_running_one_go_through_the_indexes()
    {
        await Trial("essai-1");
        await RunJobs();
        _sql.Queries.Clear();
        await Get();

        var plan = "";
        foreach (var (sql, parameter) in _sql.Queries.Where(q => q.Sql.Contains("job_source_trials", StringComparison.Ordinal)).ToList())
        {
            plan += await Explain(sql, parameter);
        }

        TestContext.Current.TestOutputHelper!.WriteLine(plan);
        foreach (var index in new[] { "ix_job_source_trials_source", "pk_ai_job_completed_steps", "ix_ai_calls_job", "pk_ai_call_results" })
        {
            Assert.Contains(index, plan, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("Seq Scan", plan, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_demonstration_tries_sources_once_and_leaves_one_active_and_one_stopped()
    {
        using var output = new StringWriter();
        Assert.Equal(0, await OperatorCommands.Run(_api.Factory.Services, ["catalog", "seed-demo"], output, Ct));
        Assert.Equal(0, await OperatorCommands.Run(_api.Factory.Services, ["catalog", "seed-demo"], output, Ct));

        Assert.Equal(3L, await _api.Scalar<long>("SELECT count(*) FROM job_source_trials"));
        Assert.Equal(1L, await _api.Scalar<long>("SELECT count(*) FROM job_source_trials WHERE read_count = 0"));
        Assert.Equal(1L, await _api.Scalar<long>("SELECT count(*) FROM job_source_completed_steps WHERE step = 'active'"));
        Assert.Equal(1L, await _api.Scalar<long>("SELECT count(*) FROM job_source_completed_steps WHERE step = 'stopped'"));
    }

    [Theory]
    [InlineData("/offres")]
    [InlineData("/job/2")]
    public async Task UC119_R7_a_site_that_refuses_after_a_successful_trial_stops_the_source(string refused)
    {
        await Trial("essai-1");
        await RunJobs();
        await Post("activate");
        _site.Refused.Add(refused);

        await Trial("essai-2");
        await RunJobs();
        var (_, source) = await Get();
        var (status, body) = await Post("activate");

        Assert.Equal("""["site_blocked"]""", source.GetProperty("refusals").GetRawText());
        Assert.Equal("to_check", source.GetProperty("step").GetString());
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "JOB_SOURCE_READING_REFUSED"), (status, AdminApi.Code(body)));

        // Un nouvel essai sans refus lève le refus.
        _site.Refused.Clear();
        var (again, _) = await Trial("essai-3");
        await RunJobs();
        var (activated, _) = await Post("activate");
        Assert.Equal((HttpStatusCode.Accepted, HttpStatusCode.NoContent), (again, activated));
    }

    [Fact]
    public async Task UC119_R7_a_page_read_then_a_page_refused_does_not_allow_activation()
    {
        _site.Refused.Add("/job/2");

        await Trial("essai-1");
        await RunJobs();
        var (_, source) = await Get();
        var (status, body) = await Post("activate");

        Assert.Equal(1, source.GetProperty("lastTrial").GetProperty("readCount").GetInt32());
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "JOB_SOURCE_READING_REFUSED"), (status, AdminApi.Code(body)));
    }

    [Fact]
    public async Task UC119_R11_activation_judges_the_last_finished_trial()
    {
        await Trial("essai-1");
        await RunJobs();
        _site.Pages["/offres"] = "<html><body>Rien</body></html>";
        await Trial("essai-2");
        await RunJobs();

        var (_, source) = await Get();
        var (status, body) = await Post("activate");

        Assert.Contains("trial", source.GetProperty("missing").EnumerateArray().Select(m => m.GetString()));
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "JOB_SOURCE_NOT_READY"), (status, AdminApi.Code(body)));
    }

    [Fact]
    public async Task UC119_R10_a_trial_held_by_a_slow_site_delays_no_search_and_survives_a_stop_of_the_api()
    {
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _site.OnRequest = async (path, cancellationToken) =>
        {
            if (path == "/job/1")
            {
                reached.TrySetResult();
                await release.Task.WaitAsync(cancellationToken);
            }
        };
        var (_, trial) = await Trial("essai-1");
        var worker = _api.Factory.Services.GetServices<AiJobRunner>().Select(
            runner => ActivatorUtilities.CreateInstance<AiJobWorker>(_api.Factory.Services, runner)).Single();
        await worker.StartAsync(Ct);
        await reached.Task.WaitAsync(TimeSpan.FromSeconds(20), Ct);

        // Une recherche demandée pendant l'essai : sans entrée, elle finit en échec, mais elle finit.
        var search = Guid.Parse("0193d5a0-0000-7000-8000-00000000f001");
        await _api.Execute($"""
            INSERT INTO ai_jobs (id, user_id, kind, idempotency_key, requested_at)
            VALUES ('{search}', '{AdminApi.AdminId}', 'offers.search', 'recherche-1', now())
            """);
        var finished = await Waits($"SELECT count(*) FROM ai_job_completed_steps WHERE job_id = '{search}'");
        await worker.StopAsync(Ct);

        Assert.True(finished, "La recherche attend la fin de l'essai.");
        // L'arrêt de l'API n'est pas un essai trop lent : la tâche reste à faire, et reprend.
        var job = trial.GetProperty("jobId").GetGuid();
        Assert.Equal(0L, await _api.Scalar<long>($"SELECT count(*) FROM ai_job_completed_steps WHERE job_id = '{job}'"));
        release.SetResult();
        await RunJobs();
        var (_, source) = await Get();
        Assert.Equal(("done", 3), (source.GetProperty("lastTrial").GetProperty("state").GetString(),
            source.GetProperty("lastTrial").GetProperty("readCount").GetInt32()));
    }

    [Theory]
    [InlineData("/offres", 0, "too_slow")]
    [InlineData("/job/2", 1, null)]
    public async Task UC119_R10_a_trial_ends_after_its_total_time_with_what_it_read(string slow, int read, string? failure)
    {
        await DisposeApi();
        await Start(settings: ("JobCatalog:TrialMaxSeconds", "3"));
        _site.OnRequest = async (path, cancellationToken) =>
        {
            if (path == slow)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }
        };
        await Trial("essai-1");

        await RunJobs();

        var (_, source) = await Get();
        var trial = source.GetProperty("lastTrial");
        Assert.Equal(("done", read), (trial.GetProperty("state").GetString(), trial.GetProperty("readCount").GetInt32()));
        Assert.Equal(failure, trial.TryGetProperty("failure", out var said) ? said.GetString() : null);
    }

    [Fact]
    public async Task UC119_R10_the_service_tries_a_limited_number_of_sources_a_day()
    {
        await DisposeApi();
        await Start(settings: ("JobCatalog:MaxTrialsPerDay", "1"));
        var (first, asked) = await Trial("essai-1");
        var (again, same) = await Trial("essai-1");

        var (limited, body) = await Trial("essai-2", await CheckedSource("b"));

        Assert.Equal((HttpStatusCode.Accepted, HttpStatusCode.Accepted), (first, again));
        Assert.Equal(asked.GetProperty("jobId").GetGuid(), same.GetProperty("jobId").GetGuid());
        Assert.Equal((HttpStatusCode.TooManyRequests, "JOB_SOURCE_TRIAL_LIMIT"), (limited, AdminApi.Code(body)));
    }

    [Fact]
    public async Task UC120_R8_a_structured_page_that_talks_of_money_outside_the_salary_is_judged_by_the_assistant()
    {
        var assistant = new FakeAssistant(_ => new PostingAnswer(true, AsksMoney: true, new PostingDraft()));
        await DisposeApi();
        await Start(services => services.AddSingleton<IPostingAssistant>(assistant));
        _site.Pages["/offres"] = Links(1);
        _site.Pages["/job/1"] = Structured("Comptable", "Le badge se règle en somme remise au gardien.");

        await Trial("essai-1");
        await RunJobs();

        var (_, source) = await Get();
        Assert.Equal(1, assistant.Calls);
        Assert.Equal("money", source.GetProperty("lastTrial").GetProperty("refused")[0].GetProperty("reason").GetString());
    }

    [Fact]
    public async Task UC120_R7_a_trapped_page_does_not_fail_the_trial()
    {
        var trap = string.Concat(Enumerable.Repeat("a.", 4_000)) + " " + string.Concat(Enumerable.Repeat("1 ", 3_000));
        _site.Pages["/offres"] = Links(1, 2);
        _site.Pages["/job/1"] = Structured(string.Concat(Enumerable.Repeat("a.", 100_000)), trap);
        _site.Pages["/job/2"] = Structured("Vendeuse", "Boutique du marché.");

        await Trial("essai-1");
        await RunJobs();

        var (_, source) = await Get();
        var trial = source.GetProperty("lastTrial");
        Assert.Equal("done", trial.GetProperty("state").GetString());
        Assert.Contains("Vendeuse", trial.GetProperty("postings").EnumerateArray().Select(p => p.GetProperty("title").GetString()));
    }

    [Fact]
    public async Task UC120_R6_a_page_the_assistant_could_not_read_is_refused_and_the_others_are_not_read_again()
    {
        var assistant = new FakeAssistant(_ => throw new AiUnavailable());
        await DisposeApi();
        await Start(services => services.AddSingleton<IPostingAssistant>(assistant));
        _site.Pages["/offres"] = Links(1, 2);
        _site.Pages["/job/1"] = Structured("Comptable", "Cabinet de Douala.");
        _site.Pages["/job/2"] = "<html><body><h1>Vendeuse</h1></body></html>";

        await Trial("essai-1");
        await RunJobs();

        var (_, source) = await Get();
        var trial = source.GetProperty("lastTrial");
        Assert.Equal(("done", 1, 1), (trial.GetProperty("state").GetString(), trial.GetProperty("readCount").GetInt32(), assistant.Calls));
        Assert.Equal("ai_unavailable", trial.GetProperty("refused")[0].GetProperty("reason").GetString());
    }

    [Fact]
    public async Task UC120_R6_a_trial_where_no_page_could_be_read_for_lack_of_ai_fails_without_a_second_attempt()
    {
        var assistant = new FakeAssistant(_ => throw new AiUnavailable());
        await DisposeApi();
        await Start(services => services.AddSingleton<IPostingAssistant>(assistant));
        _site.Pages["/offres"] = Links(2, 5, 4);

        await Trial("essai-1");
        await RunJobs();

        var (_, source) = await Get();
        var trial = source.GetProperty("lastTrial");
        Assert.Equal(("failed", "AI_UNAVAILABLE"), (trial.GetProperty("state").GetString(), trial.GetProperty("errorCode").GetString()));
        Assert.Equal(3, assistant.Calls);
    }

    [Fact]
    public async Task UC120_R15_the_addresses_read_by_a_trial_stay_out_of_the_logs()
    {
        // Serilog remplace la fabrique des journaux : celle-ci écoute tout, à tous les niveaux.
        await DisposeApi();
        await Start(services => services.AddSingleton(_ => LoggerFactory.Create(
            logging => logging.SetMinimumLevel(LogLevel.Trace).AddProvider(_logs))));
        await Trial("essai-1");

        await RunJobs();

        Assert.NotEmpty(_logs.Entries);
        Assert.DoesNotContain(_logs.Entries, entry =>
            entry.Category.StartsWith("System.Net.Http", StringComparison.Ordinal) && entry.Text.Contains("a.essai.test", StringComparison.Ordinal));
    }

    private static string Structured(string title, string body) =>
        $$"""
        <html><head><script type="application/ld+json">{"@type":"JobPosting","title":"{{title}}"}</script></head>
        <body><h1>{{title}}</h1><p>{{body}}</p></body></html>
        """;

    private async Task<bool> Waits(string count)
    {
        for (var i = 0; i < 100; i++)
        {
            if (await _api.Scalar<long>(count) > 0)
            {
                return true;
            }

            await Task.Delay(100, Ct);
        }

        return false;
    }

    private ValueTask DisposeApi() => _api.DisposeAsync();

    private async Task<string> Explain(string sql, string parameter)
    {
        await using var connection = new NpgsqlConnection(_api.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand($"SET enable_seqscan = off; EXPLAIN {sql}", connection);
        command.Parameters.Add(new NpgsqlParameter(parameter, _id));
        var plan = new StringBuilder();
        await using var reader = await command.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct))
        {
            plan.AppendLine(reader.GetString(0));
        }

        return plan.ToString();
    }

    private static string Links(params int[] numbers) =>
        "<html><body>" + string.Concat(numbers.Select(n => $"<a href=\"/job/{n}\">Offre {n}</a>")) + "</body></html>";

    private async Task<Guid> CheckedSource(string host)
    {
        await _api.Execute($"""
            INSERT INTO job_sources (id, country_code, name, category, site_url, site_key, version)
            VALUES (gen_random_uuid(), 'CM', '{host}', '', 'https://{host}.essai.test/', '{host}.essai.test', 1);
            INSERT INTO job_source_accesses (source_id, list_url, mode, link_filter, revision)
            SELECT id, 'https://{host}.essai.test/offres', 'html', '/job/', 1 FROM job_sources WHERE name = '{host}';
            INSERT INTO job_source_states (id, source_id, step, requested_at)
            SELECT gen_random_uuid(), id, 'to_check', now() - interval '1 day' FROM job_sources WHERE name = '{host}';
            INSERT INTO job_source_completed_steps (state_id, source_id, step, outcome, completed_at)
            SELECT id, source_id, step, 'confirmed', requested_at FROM job_source_states
            WHERE source_id = (SELECT id FROM job_sources WHERE name = '{host}');
            INSERT INTO job_source_robots (source_id, checked_url, verdict, checked_at)
            SELECT id, 'https://{host}.essai.test/offres', 'allowed', now() FROM job_sources WHERE name = '{host}';
            INSERT INTO job_source_terms (source_id, verdict, note, reviewer_name, reviewed_at)
            SELECT id, 'silent', '', 'Awa', now() FROM job_sources WHERE name = '{host}'
            """);
        return await _api.Scalar<Guid>($"SELECT id FROM job_sources WHERE name = '{host}'");
    }

    private Task<(HttpStatusCode Status, JsonElement Body)> Trial(string key, Guid? source = null) =>
        _api.Post($"{Root}/sources/{source ?? _id}/trials", null, key);

    private Task<(HttpStatusCode Status, JsonElement Body)> Get() => _api.Get($"{Root}/sources/{_id}");

    private Task<(HttpStatusCode Status, JsonElement Body)> Post(string action, string? json = null) =>
        _api.Post($"{Root}/sources/{_id}/{action}", json);

    private async Task Change(string listUrl)
    {
        var (_, source) = await Get();
        var (status, _) = await _api.Put(
            $"{Root}/sources/{_id}/access",
            $$"""{"version":{{source.GetProperty("version").GetInt32()}},"listUrl":"{{listUrl}}","mode":"html"}""");
        Assert.Equal(HttpStatusCode.NoContent, status);
    }

    private Task<int> RunJobs() => _api.Factory.Services.GetRequiredService<AiJobRunner>().RunOnce(Ct);

    private sealed class Site : HttpMessageHandler
    {
        public Dictionary<string, string> Pages { get; } = [];

        public List<string> Paths { get; } = [];

        public Func<string, CancellationToken, Task>? OnRequest { get; set; }

        public HashSet<string> Refused { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path != "/robots.txt")
            {
                Paths.Add(path);
            }

            if (OnRequest is { } hook)
            {
                await hook(path, cancellationToken);
            }

            if (Refused.Contains(path))
            {
                return new HttpResponseMessage(HttpStatusCode.Forbidden);
            }

            return Pages.TryGetValue(path, out var page)
                ? new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(page, Encoding.UTF8, path == "/robots.txt" ? "text/plain" : "text/html"),
                }
                : new HttpResponseMessage(HttpStatusCode.NotFound);
        }
    }

    private sealed class FakeAssistant(Func<string, PostingAnswer> answer) : IPostingAssistant
    {
        public int Calls { get; private set; }

        public Task<PostingAnswer> Read(string pageText, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(answer(pageText));
        }

        public Task<IReadOnlyList<IReadOnlyList<string>>> Classify(
            IReadOnlyList<string> titles, IReadOnlyList<Trade> trades, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class SqlCapture : DbCommandInterceptor
    {
        public List<(string Sql, string Parameter)> Queries { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.Parameters.Count == 1 && command.CommandText.Contains("job_source_trials", StringComparison.Ordinal))
            {
                Queries.Add((command.CommandText, command.Parameters[0].ParameterName));
            }

            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }
}