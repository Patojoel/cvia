using System.Net;
using System.Text;
using System.Text.Json;

using CvIa.Application.Cv;
using CvIa.Application.Identity.Ports;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.Cv.Persistence;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-062 à UC-067 en E2E, avec l'assistant scripté : la lettre (seule ou avec le CV), le CV adapté modifié, ses versions et leur retour,
/// la mise à jour depuis le CV global, la consigne IA sur un CV adapté, et le CV adapté créé sans CV global depuis le brouillon.
/// </summary>
public sealed class TailoredCvEditsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private static readonly DateTimeOffset Start = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);

    private const string OfferText = """
        Comptable confirmé
        Entreprise : Sotrac
        Lieu : Douala
        La société recrute un comptable pour son siège.
        - Tenir la comptabilité générale
        - Préparer les déclarations fiscales
        Compétences : Sage, Excel, fiscalité
        Diplôme : Licence en comptabilité
        Expérience : 3 ans
        """;

    private const string DraftJson = """
        {"document":{"identity":{"fullName":"Awa Ngono","headline":"Assistante comptable","city":"Douala","phone":"","email":""},
        "summary":"","experiences":[{"title":"Aide-comptable","company":"Sotraco","city":"Douala","start":"2022-01","end":"",
        "missions":["je faisais la saisie des factures et je preparais les declarations tva"]}],"educations":[],"skills":["Sage"],
        "languages":[],"projects":[],"volunteering":[],"interests":[]},"step":"skills"}
        """;

    private static readonly CvDocument GlobalCv = CvDocument.Empty with
    {
        Identity = new CvIdentity("Awa Ngono", "Assistante", "Douala", "699000000", ""),
        Summary = "Assistante administrative depuis 2021.",
        Experiences =
        [
            new CvExperience("Aide-comptable", "Sotraco", "Douala", "2021-01", "", ["Saisie des factures sur Sage", "Rapprochements bancaires"]),
        ],
        Skills = ["Word", "Sage", "Excel"],
    };

    private static readonly string[] SkillsWithPaie = ["Word", "Sage", "Excel", "Paie"];
    private static readonly string[] SummaryAndSkills = ["summary", "skills"];

    private readonly RecordingOtpSender _otp = new();
    private readonly FakeTimeProvider _time = new(Start);
    private CvIaApiFactory _factory = null!;

    public async ValueTask InitializeAsync()
    {
        var connectionString = await postgres.CreateMigratedDatabase();
        _factory = new CvIaApiFactory(connectionString, configureServices: services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(_otp);
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(_time);
            services.RemoveAll<IHostedService>();
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task UC062_R2_the_cv_with_its_letter_costs_4_credits_and_the_letter_is_written_once_the_cv_is_ready()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        var balance = await Balance(access);
        var cvId = Guid.CreateVersion7();

        using var requested = await Send(access, HttpMethod.Post, "/api/v1/me/tailored-cvs",
            JsonSerializer.Serialize(new { id = cvId, offerId, language = "fr", letterTone = "formal" }), "tailor-letter");
        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        Assert.Equal(4, (await Body(requested)).GetProperty("credits").GetInt32());
        Assert.Equal(balance - 4, await Balance(access));
        Assert.Equal("writing", (await Letter(access, cvId)).GetProperty("status").GetString());

        Assert.Equal(2, await RunJobs());

        Assert.Equal("ready", (await Get(access, cvId)).GetProperty("status").GetString());
        var letter = await Letter(access, cvId);
        Assert.Equal(("ready", "formal", "fr"), (letter.GetProperty("status").GetString(), letter.GetProperty("tone").GetString(), letter.GetProperty("language").GetString()));
        var body = letter.GetProperty("body").GetString()!;
        Assert.StartsWith("Madame, Monsieur,", body, StringComparison.Ordinal);
        Assert.Contains("Sotrac", body, StringComparison.Ordinal);
        Assert.Equal(balance - 4, await Balance(access));

        // R6 : PDF et Word gratuits.
        using var pdf = await Send(access, HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}/letter/document.pdf");
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Awa_Ngono_Lettre.pdf", pdf.Content.Headers.ContentDisposition?.FileName);
        using var word = await Send(access, HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}/letter/document.docx");
        Assert.Equal(HttpStatusCode.OK, word.StatusCode);
    }

    [Fact]
    public async Task UC062_a_letter_alone_costs_2_credits_can_be_edited_by_hand_and_restored()
    {
        var access = await SignUpWithGlobalCv();
        var cvId = await ReadyTailoredCv(access);
        var balance = await Balance(access);

        using var requested = await Send(access, HttpMethod.Post, $"/api/v1/me/tailored-cvs/{cvId}/letter",
            """{"tone":"modern"}""", "letter-1");
        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        Assert.Equal(2, (await Body(requested)).GetProperty("credits").GetInt32());
        Assert.Equal(1, await RunJobs());
        Assert.Equal(balance - 2, await Balance(access));

        var letter = await Letter(access, cvId);
        var written = letter.GetProperty("body").GetString()!;
        Assert.StartsWith("Bonjour,", written, StringComparison.Ordinal);
        var version = letter.GetProperty("version").GetInt32();

        _time.Advance(TimeSpan.FromMinutes(1));
        using var edited = await Send(access, HttpMethod.Put, $"/api/v1/me/tailored-cvs/{cvId}/letter",
            JsonSerializer.Serialize(new { version, body = "Mon texte à moi." }));
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        using var stale = await Send(access, HttpMethod.Put, $"/api/v1/me/tailored-cvs/{cvId}/letter",
            JsonSerializer.Serialize(new { version, body = "Autre texte." }));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("Mon texte à moi.", (await Letter(access, cvId)).GetProperty("body").GetString());

        var versions = await Versions(access, $"/api/v1/me/tailored-cvs/{cvId}/letter/versions");
        Assert.Equal(["edited", "generated"], versions.Select(v => v.GetProperty("reason").GetString()!));

        _time.Advance(TimeSpan.FromMinutes(1));
        using var restored = await Send(access, HttpMethod.Post,
            $"/api/v1/me/tailored-cvs/{cvId}/letter/versions/{versions[1].GetProperty("id").GetGuid()}/restore");
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        Assert.Equal(written, (await Letter(access, cvId)).GetProperty("body").GetString());
        Assert.Equal(3, (await Versions(access, $"/api/v1/me/tailored-cvs/{cvId}/letter/versions")).Count);

        // R4 : changer de ton réécrit la lettre et se paie à nouveau ; il ne reste que 0 crédit.
        using var poor = await Send(access, HttpMethod.Post, $"/api/v1/me/tailored-cvs/{cvId}/letter", """{"tone":"formal"}""", "letter-2");
        Assert.Equal("INSUFFICIENT_CREDITS", (await Body(poor)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task UC064_UC065_an_edited_tailored_cv_keeps_its_versions_and_can_go_back()
    {
        var access = await SignUpWithGlobalCv();
        var cvId = await ReadyTailoredCv(access);
        var cv = await Get(access, cvId);
        var original = cv.GetProperty("document");
        var version = cv.GetProperty("version").GetInt32();

        var changed = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(original.GetRawText())!;
        changed["summary"] = JsonSerializer.SerializeToElement("Comptable rigoureuse, à l'aise sur Sage.");
        _time.Advance(TimeSpan.FromMinutes(1));
        using var saved = await Send(access, HttpMethod.Put, $"/api/v1/me/tailored-cvs/{cvId}/document",
            JsonSerializer.Serialize(new { version, document = changed }));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(version + 1, (await Body(saved)).GetProperty("version").GetInt32());
        using var stale = await Send(access, HttpMethod.Put, $"/api/v1/me/tailored-cvs/{cvId}/document",
            JsonSerializer.Serialize(new { version, document = changed }));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("Comptable rigoureuse, à l'aise sur Sage.", (await Get(access, cvId)).GetProperty("document").GetProperty("summary").GetString());

        var versions = await Versions(access, $"/api/v1/me/tailored-cvs/{cvId}/versions");
        Assert.Equal(["edited", "generated"], versions.Select(v => v.GetProperty("reason").GetString()!));

        _time.Advance(TimeSpan.FromMinutes(1));
        using var restored = await Send(access, HttpMethod.Post,
            $"/api/v1/me/tailored-cvs/{cvId}/versions/{versions[1].GetProperty("id").GetGuid()}/restore");
        Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
        Assert.Equal(original.GetProperty("summary").GetString(), (await Get(access, cvId)).GetProperty("document").GetProperty("summary").GetString());
        Assert.Equal("restored", (await Versions(access, $"/api/v1/me/tailored-cvs/{cvId}/versions"))[0].GetProperty("reason").GetString());

        using var unknown = await Send(access, HttpMethod.Post, $"/api/v1/me/tailored-cvs/{cvId}/versions/{Guid.CreateVersion7()}/restore");
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public async Task UC067_the_global_cv_additions_are_copied_into_the_chosen_tailored_cvs_for_free()
    {
        var access = await SignUpWithGlobalCv();
        var cvId = await ReadyTailoredCv(access);
        Assert.Empty(await Updates(access));

        using var global = await Send(access, HttpMethod.Get, "/api/v1/me/cv");
        var globalBody = await Body(global);
        var document = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(globalBody.GetProperty("document").GetRawText())!;
        document["skills"] = JsonSerializer.SerializeToElement(SkillsWithPaie);
        using var edited = await Send(access, HttpMethod.Put, "/api/v1/me/cv",
            JsonSerializer.Serialize(new { document, version = globalBody.GetProperty("version").GetInt32() }));
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);

        var updates = await Updates(access);
        Assert.Equal([cvId], updates.Select(u => u.GetProperty("id").GetGuid()));
        var balance = await Balance(access);

        _time.Advance(TimeSpan.FromMinutes(1));
        using var updated = await Send(access, HttpMethod.Post, "/api/v1/me/tailored-cvs/updates", JsonSerializer.Serialize(new { ids = new[] { cvId } }));
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(1, (await Body(updated)).GetProperty("updated").GetInt32());
        Assert.Contains("Paie", (await Get(access, cvId)).GetProperty("document").GetProperty("skills").EnumerateArray().Select(s => s.GetString()));
        Assert.Equal("updated", (await Versions(access, $"/api/v1/me/tailored-cvs/{cvId}/versions"))[0].GetProperty("reason").GetString());
        Assert.Empty(await Updates(access));
        Assert.Equal(balance, await Balance(access));
    }

    [Fact]
    public async Task UC064_R2_an_ai_instruction_on_a_tailored_cv_costs_1_credit_and_leaves_it_unchanged_until_kept()
    {
        var access = await SignUpWithGlobalCv();
        var cvId = await ReadyTailoredCv(access);
        var before = (await Get(access, cvId)).GetProperty("document").GetProperty("summary").GetString();

        using var requested = await Send(access, HttpMethod.Post, "/api/v1/me/cv/improvements",
            JsonSerializer.Serialize(new { sections = SummaryAndSkills, tone = "formal", language = "fr", tailoredCvId = cvId }), "improve-tailored");
        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        var body = await Body(requested);
        Assert.Equal(1, body.GetProperty("credits").GetInt32());
        Assert.Equal(1, await RunJobs());

        using var improvement = await Send(access, HttpMethod.Get, $"/api/v1/me/cv/improvements/{body.GetProperty("jobId").GetGuid()}");
        Assert.Equal(HttpStatusCode.OK, improvement.StatusCode);
        Assert.NotEqual(0, (await Body(improvement)).GetProperty("proposals").GetArrayLength());
        Assert.Equal(before, (await Get(access, cvId)).GetProperty("document").GetProperty("summary").GetString());
    }

    [Fact]
    public async Task UC063_without_a_global_cv_the_draft_becomes_the_global_cv_then_the_tailored_cv_for_4_credits()
    {
        var access = await SignUp();
        await Relay();
        var offerId = await ReadyOffer(access);
        var balance = await Balance(access);
        var cvId = Guid.CreateVersion7();

        using var incomplete = await Send(access, HttpMethod.Post, "/api/v1/me/tailored-cvs/from-draft",
            JsonSerializer.Serialize(new { id = cvId, offerId, language = "fr" }), "from-draft-0");
        Assert.Equal("CV_DRAFT_INCOMPLETE", (await Body(incomplete)).GetProperty("code").GetString());

        using (await Send(access, HttpMethod.Put, "/api/v1/me/cv/draft", DraftJson))
        {
        }

        using var requested = await Send(access, HttpMethod.Post, "/api/v1/me/tailored-cvs/from-draft",
            JsonSerializer.Serialize(new { id = cvId, offerId, language = "fr" }), "from-draft-1");
        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        Assert.Equal(4, (await Body(requested)).GetProperty("credits").GetInt32());
        Assert.Equal(balance - 4, await Balance(access));

        // Sécurité : supprimer le CV pendant la génération rendrait les crédits pour un CV global déjà composé.
        using var early = await Send(access, HttpMethod.Delete, $"/api/v1/me/tailored-cvs/{cvId}");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, early.StatusCode);
        Assert.Equal("TAILORED_CV_NOT_READY", (await Body(early)).GetProperty("code").GetString());

        Assert.Equal(1, await RunJobs());

        using var global = await Send(access, HttpMethod.Get, "/api/v1/me/cv");
        Assert.Equal(HttpStatusCode.OK, global.StatusCode);
        var cv = await Get(access, cvId);
        Assert.Equal("ready", cv.GetProperty("status").GetString());
        Assert.Equal("Sotraco", cv.GetProperty("document").GetProperty("experiences")[0].GetProperty("company").GetString());
        Assert.Equal(balance - 4, await Balance(access));

        using var again = await Send(access, HttpMethod.Post, "/api/v1/me/tailored-cvs/from-draft",
            JsonSerializer.Serialize(new { id = Guid.CreateVersion7(), offerId, language = "fr" }), "from-draft-2");
        Assert.Equal("GLOBAL_CV_EXISTS", (await Body(again)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task UC062_UC065_the_letter_and_versions_of_another_account_are_not_found()
    {
        var owner = await SignUpWithGlobalCv();
        var cvId = await ReadyTailoredCv(owner);
        using (await Send(owner, HttpMethod.Post, $"/api/v1/me/tailored-cvs/{cvId}/letter", """{"tone":"formal"}""", "letter-owner"))
        {
            await RunJobs();
        }

        var stranger = await SignUp("698765432");
        foreach (var (method, url, json) in new (HttpMethod, string, string?)[]
        {
            (HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}/letter", null),
            (HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}/letter/versions", null),
            (HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}/letter/document.pdf", null),
            (HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}/versions", null),
            (HttpMethod.Put, $"/api/v1/me/tailored-cvs/{cvId}/letter", """{"version":0,"body":"Volé"}"""),
            (HttpMethod.Post, "/api/v1/me/tailored-cvs/updates", JsonSerializer.Serialize(new { ids = new[] { cvId } })),
        })
        {
            using var response = await Send(stranger, method, url, json);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        using var letter = await Send(stranger, HttpMethod.Post, $"/api/v1/me/tailored-cvs/{cvId}/letter", """{"tone":"formal"}""", "letter-stranger");
        Assert.Equal(HttpStatusCode.NotFound, letter.StatusCode);
    }

    private async Task<Guid> ReadyTailoredCv(string access)
    {
        var offerId = await ReadyOffer(access);
        var cvId = Guid.CreateVersion7();
        using var requested = await Send(access, HttpMethod.Post, "/api/v1/me/tailored-cvs",
            JsonSerializer.Serialize(new { id = cvId, offerId, language = "fr" }), $"tailor-{cvId}");
        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        Assert.Equal(1, await RunJobs());
        return cvId;
    }

    private async Task<string> SignUpWithGlobalCv()
    {
        var access = await SignUp();
        await Relay();
        using var me = await Send(access, HttpMethod.Get, "/api/v1/me");
        var userId = (await Body(me)).GetProperty("id").GetGuid();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        db.GlobalCvs.Add(new GlobalCvRecord
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Content = CvDocumentJson.Serialize(GlobalCv),
            SchemaVersion = CvDocument.SchemaVersion,
            UpdatedAt = Start,
        });
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return access;
    }

    private async Task<Guid> ReadyOffer(string access)
    {
        var offerId = Guid.CreateVersion7();
        using var submitted = await Send(access, HttpMethod.Post, "/api/v1/me/job-offers", JsonSerializer.Serialize(new { id = offerId, text = OfferText }));
        Assert.Equal(HttpStatusCode.Accepted, submitted.StatusCode);
        Assert.Equal(1, await RunJobs());
        return offerId;
    }

    private async Task<JsonElement> Get(string access, Guid cvId)
    {
        using var cv = await Send(access, HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}");
        Assert.Equal(HttpStatusCode.OK, cv.StatusCode);
        return await Body(cv);
    }

    private async Task<JsonElement> Letter(string access, Guid cvId)
    {
        using var letter = await Send(access, HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}/letter");
        Assert.Equal(HttpStatusCode.OK, letter.StatusCode);
        return await Body(letter);
    }

    private async Task<List<JsonElement>> Versions(string access, string url)
    {
        using var versions = await Send(access, HttpMethod.Get, url);
        Assert.Equal(HttpStatusCode.OK, versions.StatusCode);
        return (await Body(versions)).EnumerateArray().ToList();
    }

    private async Task<List<JsonElement>> Updates(string access)
    {
        using var updates = await Send(access, HttpMethod.Get, "/api/v1/me/tailored-cvs/updates");
        Assert.Equal(HttpStatusCode.OK, updates.StatusCode);
        return (await Body(updates)).EnumerateArray().ToList();
    }

    private async Task<string> SignUp(string nationalNumber = "612345678")
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Request(null, HttpMethod.Post, "/api/v1/auth/otp/request",
            $$"""{"countryCode":"CM","nationalNumber":"{{nationalNumber}}","channel":"whatsapp","uiLanguage":"fr","termsVersion":"{{CvIaApiFactory.TermsVersion}}"}""");
        using var requested = await client.SendAsync(request, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, requested.StatusCode);
        var device = requested.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_device=", StringComparison.Ordinal)).Split(';')[0];

        using var verify = Request(null, HttpMethod.Post, "/api/v1/auth/otp/verify", $$"""{"phoneNumber":"+237{{nationalNumber}}","code":"{{_otp.Sent[^1].Code}}"}""");
        verify.Headers.Add("Cookie", device);
        using var verified = await client.SendAsync(verify, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, verified.StatusCode);
        var access = verified.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith("cvia_at=", StringComparison.Ordinal)).Split(';')[0];
        return access["cvia_at=".Length..];
    }

    private async Task Relay() =>
        await _factory.Services.GetRequiredService<OutboxProcessor>().ProcessBatch(TestContext.Current.CancellationToken);

    private Task<int> RunJobs() => _factory.Services.GetRequiredService<AiJobRunner>().RunOnce(TestContext.Current.CancellationToken);

    private async Task<int> Balance(string access)
    {
        using var credits = await Send(access, HttpMethod.Get, "/api/v1/me/credits");
        return (await Body(credits)).GetProperty("balance").GetInt32();
    }

    private async Task<HttpResponseMessage> Send(string access, HttpMethod method, string url, string? json = null, string? key = null)
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        using var request = Request(access, method, url, json);
        if (key is not null)
        {
            request.Headers.Add("Idempotency-Key", key);
        }

        return await client.SendAsync(request, TestContext.Current.CancellationToken);
    }

    private static HttpRequestMessage Request(string? access, HttpMethod method, string url, string? json = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        request.Headers.Add("X-CvIa-Request", "1");
        if (access is not null)
        {
            request.Headers.Add("Cookie", $"cvia_at={access}");
        }

        return request;
    }

    private static async Task<JsonElement> Body(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return body.RootElement.Clone();
    }
}