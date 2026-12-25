using System.Net;

using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Ports;
using CvIa.Application.JobOffers.Ports;
using CvIa.Domain.JobOffers.Errors;
using CvIa.Infrastructure.Cv.Assistant;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-082 : chaque appel au modèle laisse son action, son compte et son coût.</summary>
public sealed class AiCallCostsTests(PostgresFixture postgres) : IAsyncLifetime, IDisposable
{
    private const string Review =
        """{"title":"Aide-comptable","summary":"Clair","weak":[],"precise":[],"skills":"Sage","language":"fr"}""";

    private readonly FakeChatClient _model = new();
    private CandidateApi _api = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => _api = await CandidateApi.Start(
        postgres, new DateTimeOffset(2027, 1, 10, 9, 0, 0, TimeSpan.Zero), services =>
        {
            services.RemoveAll<ICvAssistant>();
            services.AddSingleton<ICvAssistant>(provider => new ReportedCvAssistant(
                new ScriptedCvAssistant(), provider.GetRequiredService<IAiCallLog>(), provider.GetRequiredService<IActivePrompts>()));
            services.RemoveAll<IJobOfferPageFetcher>();
            services.AddSingleton<IJobOfferPageFetcher>(new OnePage());
        });

    public ValueTask DisposeAsync() => _api.DisposeAsync();

    public void Dispose() => _model.Dispose();

    private Task<List<Row>> Calls() => _api.Db(db => db.Database.SqlQuery<Row>($"""
        SELECT c.user_id, c.job_id, c.country_code::text AS country_code, c.ui_language, c.action, r.model, r.prompt_version, r.outcome,
               r.cost_usd_micros
        FROM ai_calls c JOIN ai_call_results r ON r.call_id = c.id
        ORDER BY c.called_at
        """).ToListAsync(Ct));

    /// <summary>Le vrai adapter sur un modèle de test, à la place du double scénarisé.</summary>
    private async Task<CandidateApi> WithRealAssistant()
    {
        await _api.DisposeAsync();
        _api = await CandidateApi.Start(postgres, new DateTimeOffset(2027, 1, 10, 9, 0, 0, TimeSpan.Zero), services =>
        {
            services.RemoveAll<ICvAssistant>();
            services.AddSingleton<ICvAssistant>(provider => new ChatClientCvAssistant(
                _model, "model-a", provider.GetRequiredService<IAiCallLog>(), provider.GetRequiredService<IActivePrompts>(), NullLogger<ChatClientCvAssistant>.Instance));
        });
        return _api;
    }

    private async Task<Guid> Score(string access)
    {
        var job = await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, "/api/v1/me/cv/score");
        await _api.RunJobs();
        return job.GetProperty("jobId").GetGuid();
    }

    [Fact]
    public async Task A_call_made_during_a_request_is_charged_to_the_account_that_made_it()
    {
        var access = await _api.SignUp();

        await _api.Expect(HttpStatusCode.OK, access, HttpMethod.Post, "/api/v1/me/cv/rewrites",
            new { text = "saisie des factures sur sage", kind = "missions", language = "fr" });

        var call = Assert.Single(await Calls());
        Assert.Equal(((Guid?)await _api.UserId(access), (Guid?)null, "cv.rewrite"), (call.UserId, call.JobId, call.Action));
    }

    // S3 et S4 : lire une offre coûte, la resservir depuis le cache ne coûte rien (R6).
    [Fact]
    public async Task Reading_an_offer_costs_and_serving_it_again_from_the_cache_does_not()
    {
        var first = await _api.SignUp("612345678");
        await Submit(first, HttpStatusCode.Accepted);
        var second = await _api.SignUp("699999999");
        await Submit(second, HttpStatusCode.Created);

        var call = Assert.Single(await Calls());
        Assert.Equal(("offer.read", "scripted", "job-offer-reader/v2", "succeeded"), (call.Action, call.Model, call.PromptVersion, call.Outcome));
        Assert.Equal(await _api.UserId(first), call.UserId);
        Assert.NotNull(call.JobId);
        // 1 000 jetons lus à 0,10 $ et 200 écrits à 0,40 $ par million.
        Assert.Equal(180, call.CostUsdMicros);

        async Task Submit(string access, HttpStatusCode expected)
        {
            await _api.Expect(expected, access, HttpMethod.Post, "/api/v1/me/job-offers/links",
                new { id = Guid.CreateVersion7(), url = OnePage.Url });
            await _api.RunJobs();
        }
    }

    // S1 et S2 : la tâche redemande après une sortie invalide ; deux appels, une seule action.
    [Fact]
    public async Task A_task_that_asks_twice_leaves_two_calls_for_one_action()
    {
        await WithRealAssistant();
        var access = await _api.SignUpWithGlobalCv();
        _model.Answers("pas du JSON").Answers(Review);

        var jobId = await Score(access);

        var calls = await Calls();
        Assert.Equal(["output_rejected", "succeeded"], calls.Select(c => c.Outcome).Order(StringComparer.Ordinal));
        Assert.All(calls, c => Assert.Equal(((Guid?)jobId, "cv.review", "CM", "fr"), (c.JobId, c.Action, c.CountryCode, c.UiLanguage)));
    }

    [Fact]
    public async Task The_cost_of_a_task_that_fails_is_kept()
    {
        await WithRealAssistant();
        var access = await _api.SignUpWithGlobalCv();
        _model.Fails().Fails();

        await Score(access);

        Assert.Equal(["provider_failed", "provider_failed"], (await Calls()).Select(c => c.Outcome));
    }

    // S5 et R5.
    [Fact]
    public async Task An_uncounted_call_has_an_unknown_cost_and_stays_without_its_account_once_the_account_is_gone()
    {
        await WithRealAssistant();
        var access = await _api.SignUpWithGlobalCv();
        _model.Answers(Review, input: null);
        await Score(access);
        Assert.Null(Assert.Single(await Calls()).CostUsdMicros);

        var userId = await _api.UserId(access);
        await _api.Db(db => db.Database.ExecuteSqlAsync($"DELETE FROM users WHERE id = {userId}", Ct));

        Assert.Null(Assert.Single(await Calls()).UserId);
    }

    private sealed class Row
    {
        public Guid? UserId { get; set; }
        public Guid? JobId { get; set; }
        public string? CountryCode { get; set; }
        public string? UiLanguage { get; set; }
        public string Action { get; set; } = "";
        public string Model { get; set; } = "";
        public string PromptVersion { get; set; } = "";
        public string Outcome { get; set; } = "";
        public long? CostUsdMicros { get; set; }
    }

    private sealed class OnePage : IJobOfferPageFetcher
    {
        public const string Url = "https://emploi.example/offre/1";

        public Task<JobOfferPage> Fetch(string url, CancellationToken cancellationToken) => url == Url
            ? Task.FromResult(new JobOfferPage("Comptable, poste à pourvoir à Douala\nEntreprise : Sotrac\n- Tenir la comptabilité", url))
            : throw new JobOfferLinkUnreadable();
    }
}