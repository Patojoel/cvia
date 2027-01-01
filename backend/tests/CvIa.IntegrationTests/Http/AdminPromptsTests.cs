using System.Globalization;
using System.Net;
using System.Text.Json;

using CvIa.Application.Ai.Commands.ActivatePromptVersion;
using CvIa.Application.Ai.Ports;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Infrastructure.Cv.Assistant;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-084 en E2E : la version utilisée des consignes. La deuxième version n'existe que dans ces tests.</summary>
public sealed class AdminPromptsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Url = "/api/v1/admin/prompts";
    private const string Active = "/api/v1/admin/prompts/cv-assistant/active-version";
    private const string Review =
        """{"title":"Aide-comptable","summary":"Clair","weak":[],"precise":[],"skills":"Sage","language":"fr"}""";

    private static readonly Guid Candidate = Guid.Parse("0193d5a0-0000-7000-8000-0000000000c1");
    private static readonly PromptFamily Second = new(
        PromptFamily.CvAssistant, [new PromptVersion("cv-assistant/v10", (_, instructions) => instructions + "\nVERSION NEUF")]);

    private AdminApi _api = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _api = await AdminApi.Start(postgres, services => services.AddSingleton(Second));
        await _api.AddUser(Candidate, "+237612345678");
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    private static string Choice(string version, int read = 0) => $$"""{"activeVersion":"{{version}}","version":{{read}}}""";

    private async Task<JsonElement> Prompt(string name)
    {
        var (status, body) = await _api.Get(Url);
        Assert.Equal(HttpStatusCode.OK, status);
        return body.GetProperty("prompts").EnumerateArray().Single(p => p.GetProperty("prompt").GetString() == name);
    }

    private Task<long> Journaled() =>
        _api.Scalar<long>("SELECT count(*) FROM admin_audit_entries WHERE action = 'prompt.version_activated'");

    private static string DaysAgo(int days) => DateTimeOffset.UtcNow.AddDays(-days).ToString("O", CultureInfo.InvariantCulture);

    [Fact]
    public async Task R1_each_family_is_listed_with_its_delivered_versions_and_their_calls_of_the_last_thirty_days()
    {
        var job = Guid.CreateVersion7();
        await _api.AiCall(DaysAgo(1), cost: 1000, outcome: "output_rejected", job: job);
        await _api.AiCall(DaysAgo(1), cost: 1200, job: job);
        await _api.AiCall(DaysAgo(2), cost: null);
        await _api.AiCall(DaysAgo(31), cost: 9000);

        var (status, body) = await _api.Get(Url);

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(
            ["cv-assistant", "job-offer-reader", "photo-retouch", "posting-reader"],
            body.GetProperty("prompts").EnumerateArray().Select(p => p.GetProperty("prompt").GetString()));
        var assistant = await Prompt("cv-assistant");
        Assert.Equal(("cv-assistant/v9", 0), (assistant.GetProperty("activeVersion").GetString(), assistant.GetProperty("version").GetInt32()));
        Assert.Equal(
            [("cv-assistant/v9", 3, 2, 1, 2200L, 1), ("cv-assistant/v10", 0, 0, 0, 0L, 0)],
            assistant.GetProperty("versions").EnumerateArray().Select(v => (
                v.GetProperty("name").GetString(), v.GetProperty("calls").GetInt32(), v.GetProperty("actions").GetInt32(),
                v.GetProperty("actionsWithKnownCost").GetInt32(), v.GetProperty("knownCostUsdMicros").GetInt64(),
                v.GetProperty("failedCalls").GetInt32())));
        // R2 : aucun texte de consigne ne sort.
        Assert.DoesNotContain("VERSION NEUF", body.GetRawText(), StringComparison.Ordinal);
    }

    // S2.
    [Fact]
    public async Task S2_a_delivered_version_is_activated_and_journaled_then_the_previous_one_comes_back()
    {
        var (status, _) = await _api.Put(Active, Choice("cv-assistant/v10"));

        Assert.Equal(HttpStatusCode.NoContent, status);
        var assistant = await Prompt("cv-assistant");
        Assert.Equal(("cv-assistant/v10", 1), (assistant.GetProperty("activeVersion").GetString(), assistant.GetProperty("version").GetInt32()));
        Assert.Equal(1, await Journaled());

        Assert.Equal(HttpStatusCode.NoContent, (await _api.Put(Active, Choice("cv-assistant/v9", 1))).Status);
        Assert.Equal("cv-assistant/v9", (await Prompt("cv-assistant")).GetProperty("activeVersion").GetString());
        Assert.Equal(2, await Journaled());
    }

    [Fact]
    public async Task RC4_the_same_choice_sent_again_changes_nothing()
    {
        await _api.Put(Active, Choice("cv-assistant/v10"));

        var (status, _) = await _api.Put(Active, Choice("cv-assistant/v10"));

        Assert.Equal(HttpStatusCode.NoContent, status);
        Assert.Equal(1, (await Prompt("cv-assistant")).GetProperty("version").GetInt32());
        Assert.Equal(1, await Journaled());
    }

    [Fact]
    public async Task RC5_a_choice_made_on_an_old_reading_is_a_conflict()
    {
        await _api.Put(Active, Choice("cv-assistant/v10"));

        var (status, body) = await _api.Put(Active, Choice("cv-assistant/v9"));

        Assert.Equal((HttpStatusCode.Conflict, "CONCURRENCY_CONFLICT"), (status, AdminApi.Code(body)));
    }

    [Fact]
    public async Task R2_a_version_that_is_not_delivered_is_refused()
    {
        var (status, body) = await _api.Put(Active, Choice("cv-assistant/v42"));

        Assert.Equal((HttpStatusCode.UnprocessableEntity, "PROMPT_VERSION_UNKNOWN"), (status, AdminApi.Code(body)));
        Assert.Equal(0, await Journaled());
    }

    [Fact]
    public async Task An_unknown_family_is_not_found()
    {
        var (status, body) = await _api.Put("/api/v1/admin/prompts/inconnue/active-version", Choice("cv-assistant/v9"));

        Assert.Equal((HttpStatusCode.NotFound, "PROMPT_NOT_FOUND"), (status, AdminApi.Code(body)));
    }

    [Theory]
    [InlineData("""{"version":0}""")]
    [InlineData("""{"activeVersion":"","version":0}""")]
    [InlineData("""{"activeVersion":"cv-assistant/v10","version":-1}""")]
    public async Task An_invalid_body_is_a_bad_request(string json) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await _api.Put(Active, json)).Status);

    [Fact]
    public async Task The_routes_are_closed_to_anyone_but_an_admin()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _api.Get(Url, asUser: Candidate)).Status);
        Assert.Equal(HttpStatusCode.NotFound, (await _api.Put(Active, Choice("cv-assistant/v10"), asUser: Candidate)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _api.Get(Url, asUser: Guid.Empty)).Status);
    }

    // S1 et R3 : la tâche qui redemande garde la version avec laquelle elle a commencé ; la suivante prend la nouvelle.
    [Fact]
    public async Task S1_R3_a_task_in_progress_keeps_its_version_and_the_next_one_takes_the_new_one()
    {
        using var model = new FakeChatClient();
        var log = new RecordingAiCallLog();
        await using var api = await CandidateApi.Start(postgres, new DateTimeOffset(2027, 1, 10, 9, 0, 0, TimeSpan.Zero), services =>
        {
            services.AddSingleton(Second);
            services.RemoveAll<ICvAssistant>();
            services.AddSingleton<ICvAssistant>(provider => new ChatClientCvAssistant(
                model, "model-a", log, provider.GetRequiredService<IActivePrompts>(), NullLogger<ChatClientCvAssistant>.Instance));
        });
        var access = await api.SignUpWithGlobalCv();
        var admin = await api.UserId(access);
        model.BeforeAnswer = async () =>
        {
            model.BeforeAnswer = null;
            using var scope = api.Factory.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().Send(
                new ActivatePromptVersionCommand(admin, PromptFamily.CvAssistant, "cv-assistant/v10", 0), Ct);
        };
        model.Answers("pas du JSON").Answers(Review).Answers(Review);

        await Score(access);
        await Score(await api.SignUpWithGlobalCv("699999999"));

        Assert.Equal(["cv-assistant/v9", "cv-assistant/v9", "cv-assistant/v10"], log.Calls.Select(c => c.PromptVersion));
        Assert.Equal([false, false, true], model.Instructions.Select(i => i.Contains("VERSION NEUF", StringComparison.Ordinal)));

        async Task Score(string by)
        {
            await api.Expect(HttpStatusCode.Accepted, by, HttpMethod.Post, "/api/v1/me/cv/score");
            await api.RunJobs();
        }
    }
}