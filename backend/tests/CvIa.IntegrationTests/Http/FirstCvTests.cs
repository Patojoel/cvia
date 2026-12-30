using System.Net;
using System.Text.Json;

using CvIa.Application.Identity.Ports;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-038 et UC-039 en E2E : créer son premier CV à la main, gratuitement, avec les réponses proposées pour son pays.</summary>
public sealed class FirstCvTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string CvUrl = "/api/v1/me/cv";
    private const string DraftUrl = "/api/v1/me/cv/draft";

    private readonly RecordingOtpSender _otp = new();
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_otp);
            services.RemoveAll<IHostedService>();
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task UC038_R4_the_cv_is_created_free_with_exactly_the_answers_and_the_draft_is_forgotten()
    {
        var access = await SignUp();
        await _factory.Services.GetRequiredService<OutboxProcessor>().ProcessBatch(TestContext.Current.CancellationToken);
        var before = await Balance(access);
        using var draft = await Send(access, HttpMethod.Put, DraftUrl, $$"""{"document":{{Document()}},"step":"layout.template"}""");
        Assert.Equal(HttpStatusCode.OK, draft.StatusCode);
        var id = Guid.CreateVersion7();

        using var created = await Send(access, HttpMethod.Post, CvUrl, Create(id));

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(id, (await Body(created)).GetProperty("globalCvId").GetGuid());
        using var read = await Send(access, HttpMethod.Get, CvUrl);
        var document = (await Body(read)).GetProperty("document");
        Assert.Equal("Awa Ngono", document.GetProperty("identity").GetProperty("fullName").GetString());
        Assert.Equal("Saisir les factures", document.GetProperty("experiences")[0].GetProperty("missions")[0].GetString());
        using var forgotten = await Send(access, HttpMethod.Get, DraftUrl);
        Assert.Equal("", (await Body(forgotten)).GetProperty("step").GetString());
        Assert.Equal(before, await Balance(access));
    }

    [Fact]
    public async Task UC038_R6_the_same_request_sent_twice_gives_the_same_cv_and_another_one_is_refused()
    {
        var access = await SignUp();
        var id = Guid.CreateVersion7();
        using var first = await Send(access, HttpMethod.Post, CvUrl, Create(id));

        using var again = await Send(access, HttpMethod.Post, CvUrl, Create(id));
        using var second = await Send(access, HttpMethod.Post, CvUrl, Create(Guid.CreateVersion7()));

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Created, again.StatusCode);
        Assert.Equal(id, (await Body(again)).GetProperty("globalCvId").GetGuid());
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("GLOBAL_CV_EXISTS", (await Body(second)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task UC038_R5_a_cv_without_a_name_or_without_an_id_is_refused()
    {
        var access = await SignUp();

        using var unnamed = await Send(access, HttpMethod.Post, CvUrl, Create(Guid.CreateVersion7(), name: " "));
        using var withoutId = await Send(access, HttpMethod.Post, CvUrl, Create(Guid.Empty));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, unnamed.StatusCode);
        Assert.Equal("CV_DRAFT_INCOMPLETE", (await Body(unnamed)).GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, withoutId.StatusCode);
    }

    [Fact]
    public async Task UC038_ownership_an_id_taken_by_another_account_is_a_conflict_that_changes_nothing()
    {
        var owner = await SignUp();
        var id = Guid.CreateVersion7();
        using var created = await Send(owner, HttpMethod.Post, CvUrl, Create(id));
        var other = await SignUp("655555555");

        using var taken = await Send(other, HttpMethod.Post, CvUrl, Create(id, name: "Paul Ndi"));

        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.DoesNotContain("Awa", await taken.Content.ReadAsStringAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
        using var none = await Send(other, HttpMethod.Get, CvUrl);
        Assert.Equal(HttpStatusCode.NotFound, none.StatusCode);
        using var kept = await Send(owner, HttpMethod.Get, CvUrl);
        Assert.Equal("Awa Ngono", (await Body(kept)).GetProperty("document").GetProperty("identity").GetProperty("fullName").GetString());
    }

    [Fact]
    public async Task UC039_R7_the_choices_are_those_of_the_country_of_the_account_in_the_language_asked()
    {
        var access = await SignUp();

        using var french = await Send(access, HttpMethod.Get, CvUrl + "/choices?language=fr");
        using var english = await Send(access, HttpMethod.Get, CvUrl + "/choices?language=en");

        Assert.Equal(HttpStatusCode.OK, french.StatusCode);
        var fr = await Body(french);
        var en = await Body(english);
        Assert.Contains("Douala", Strings(fr.GetProperty("cities")));
        Assert.Contains("Probatoire", Strings(fr.GetProperty("degrees")));
        Assert.Contains("GCE A Level", Strings(en.GetProperty("degrees")));
        Assert.Contains("Français", Strings(fr.GetProperty("languages")));
        var occupations = fr.GetProperty("occupations").EnumerateArray().ToList();
        Assert.Equal(occupations.Count, en.GetProperty("occupations").GetArrayLength());
        Assert.True(occupations.Count >= 30);
        Assert.All(occupations, occupation =>
        {
            Assert.InRange(occupation.GetProperty("tasks").GetArrayLength(), 5, 8);
            Assert.InRange(occupation.GetProperty("skills").GetArrayLength(), 5, 8);
        });
    }

    [Fact]
    public async Task UC039_a_country_without_choices_gives_empty_lists_and_an_unknown_language_is_refused()
    {
        var access = await SignUp();
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var reader = scope.ServiceProvider.GetRequiredService<CvIa.Application.Cv.Queries.GetMyCvChoices.ICvChoicesReader>();
            var none = await reader.ForCountry("NG", "en", TestContext.Current.CancellationToken);
            Assert.Empty(none.Occupations);
            Assert.Empty(none.Cities);
        }

        using var unknown = await Send(access, HttpMethod.Get, CvUrl + "/choices?language=de");

        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
    }

    [Fact]
    public async Task UC093_R1_R5_a_written_job_gives_its_choices_and_the_assistant_is_asked_once_for_everyone()
    {
        var access = await SignUp();
        var other = await SignUp("698765432");

        using var first = await Send(access, HttpMethod.Post, CvUrl + "/choices/job", Job("Logisticien"));
        using var second = await Send(other, HttpMethod.Post, CvUrl + "/choices/job", Job(" LOGISTICIEN"));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var choices = await Body(first);
        Assert.Contains("Préparer le travail (Logisticien)", Strings(choices.GetProperty("tasks")));
        Assert.NotEmpty(Strings(choices.GetProperty("skills")));
        Assert.Contains("Formation (Logisticien)", Strings(choices.GetProperty("degrees")));
        // La même réponse, telle que gardée : celle du premier, pas une nouvelle au nom écrit autrement.
        Assert.Equal(choices.GetRawText(), (await Body(second)).GetRawText());
    }

    [Fact]
    public async Task UC093_R8_a_text_that_is_not_a_job_gives_nothing_and_a_bad_request_is_refused()
    {
        var access = await SignUp();

        using var nothing = await Send(access, HttpMethod.Post, CvUrl + "/choices/job", Job("azerty"));
        using var tooShort = await Send(access, HttpMethod.Post, CvUrl + "/choices/job", Job("a"));
        using var language = await Send(access, HttpMethod.Post, CvUrl + "/choices/job", """{"title":"Logisticien","language":"de"}""");
        using var anonymous = await Send(null, HttpMethod.Post, CvUrl + "/choices/job", Job("Logisticien"));

        Assert.Empty(Strings((await Body(nothing)).GetProperty("tasks")));
        Assert.Empty(Strings((await Body(tooShort)).GetProperty("degrees")));
        Assert.Equal(HttpStatusCode.BadRequest, language.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task UC093_R5_an_old_answer_and_an_answer_the_rules_refuse_are_asked_again()
    {
        var access = await SignUp();
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CvIa.Infrastructure.Shared.Persistence.CvIaDbContext>();
            await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.ExecuteSqlRawAsync(db.Database, """
                INSERT INTO occupation_suggestions VALUES
                ('CM', 'fr', 'logisticien', ARRAY['Vieille réponse','Vieille ligne','Vieux texte'], ARRAY[]::text[], ARRAY[]::text[], now() - interval '91 days'),
                ('CM', 'fr', 'pharmacien', ARRAY['Voir www.exemple.com','Gerer les stocks','Conseiller'], ARRAY[]::text[], ARRAY[]::text[], now())
                """, TestContext.Current.CancellationToken);
        }

        using var old = await Send(access, HttpMethod.Post, CvUrl + "/choices/job", Job("Logisticien"));
        using var refused = await Send(access, HttpMethod.Post, CvUrl + "/choices/job", Job("Pharmacien"));

        Assert.Contains("Préparer le travail (Logisticien)", Strings((await Body(old)).GetProperty("tasks")));
        Assert.Contains("Préparer le travail (Pharmacien)", Strings((await Body(refused)).GetProperty("tasks")));
    }

    [Fact]
    public async Task UC093_R5_two_candidates_at_the_same_time_keep_one_answer()
    {
        var repositoryCalls = Enumerable.Range(0, 4).Select(async i =>
        {
            await using var scope = _factory.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<CvIa.Domain.Cv.IJobChoicesRepository>().Keep(
                CvIa.Domain.Cv.JobChoicesRules.SubjectOf("CM", "fr", "Pharmacien")!, new([$"Réponse {(char)('a' + i)}"], [], []), TestContext.Current.CancellationToken);
        });

        await Task.WhenAll(repositoryCalls);

        await using var read = _factory.Services.CreateAsyncScope();
        var kept = await read.ServiceProvider.GetRequiredService<CvIa.Domain.Cv.IJobChoicesRepository>().Find(
            CvIa.Domain.Cv.JobChoicesRules.SubjectOf("CM", "fr", "pharmacien")!, TestContext.Current.CancellationToken);
        Assert.Single(kept!.Tasks);
    }

    [Fact]
    public async Task Creating_a_cv_and_reading_the_choices_need_a_signed_in_user()
    {
        using var create = await Send(null, HttpMethod.Post, CvUrl, Create(Guid.CreateVersion7()));
        using var choices = await Send(null, HttpMethod.Get, CvUrl + "/choices?language=fr");

        Assert.Equal(HttpStatusCode.Unauthorized, create.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, choices.StatusCode);
    }

    // --- Mise en place ---

    private static string Job(string title) => JsonSerializer.Serialize(new { title, language = "fr" });

    private static string Document(string name = "Awa Ngono") => $$"""
        {"identity":{"fullName":"{{name}}","headline":"Comptable","city":"Douala","phone":"+237612345678","email":""},"summary":"",
        "experiences":[{"title":"Comptable","company":"Cabinet Mbarga","city":"","start":"2022","end":"2024","missions":["Saisir les factures"]}],
        "educations":[],"skills":["Excel"],"languages":[],"projects":[],"volunteering":[],"interests":[]}
        """;

    private static string Create(Guid id, string name = "Awa Ngono") => $$"""{"id":"{{id}}","document":{{Document(name)}}}""";

    private static List<string?> Strings(JsonElement array) => [.. array.EnumerateArray().Select(item => item.GetString())];

    private async Task<int> Balance(string access)
    {
        using var credits = await Send(access, HttpMethod.Get, "/api/v1/me/credits");
        return (await Body(credits)).GetProperty("balance").GetInt32();
    }

    private async Task<HttpResponseMessage> Send(string? access, HttpMethod method, string url, string? json = null)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = new HttpRequestMessage(method, url);
        request.Headers.Add("X-CvIa-Request", "1");
        if (access is not null)
        {
            request.Headers.Add("Cookie", $"cvia_at={access}");
        }

        if (json is not null)
        {
            request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static async Task<JsonElement> Body(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.Clone();
    }

    private async Task<string> SignUp(string nationalNumber = "612345678")
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Json("/api/v1/auth/otp/request",
            $$"""{"countryCode":"CM","nationalNumber":"{{nationalNumber}}","channel":"whatsapp","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""");
        using var requested = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
        var device = requested.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_device=", StringComparison.Ordinal)).Split(';')[0];

        using var verify = Json("/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237{{nationalNumber}}","code":"{{_otp.Sent[^1].Code}}"}""");
        verify.Headers.Add("Cookie", device);
        using var verified = await client.SendAsync(verify, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        var access = verified.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_at=", StringComparison.Ordinal)).Split(';')[0];
        return access["cvia_at=".Length..];
    }

    private static HttpRequestMessage Json(string url, string json)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json") };
        request.Headers.Add("X-CvIa-Request", "1");
        return request;
    }
}