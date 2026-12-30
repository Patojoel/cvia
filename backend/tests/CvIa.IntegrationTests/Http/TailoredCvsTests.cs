using System.Net;
using System.Text;
using System.Text.Json;

using CvIa.Application.Cv;
using CvIa.Application.Cv.Commands.SaveTailoringProgress;
using CvIa.Application.Cv.Ports;
using CvIa.Application.Identity.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Cv;
using CvIa.Infrastructure.Ai.Jobs;
using CvIa.Infrastructure.Cv.Assistant;
using CvIa.Infrastructure.Cv.Persistence;
using CvIa.Infrastructure.Shared.Outbox;
using CvIa.Infrastructure.Shared.Persistence;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Time.Testing;

namespace CvIa.IntegrationTests.Http;

/// <summary>
/// UC-060 et UC-061 en E2E : un CV adapté à une offre prête, généré pour 3 crédits par l'assistant scripté, puis renommé, dupliqué,
/// téléchargé et supprimé. Le CV global est posé en base (arrangement) pour garder les crédits de bienvenue à la génération.
/// </summary>
public sealed class TailoredCvsTests(PostgresFixture postgres) : IAsyncLifetime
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

    private static readonly CvDocument GlobalCv = CvDocument.Empty with
    {
        Identity = new CvIdentity("Awa Ngono", "Assistante", "Douala", "", ""),
        Summary = "Assistante administrative depuis 2021.",
        Experiences =
        [
            new CvExperience("Secrétaire", "Orange", "Yaoundé", "2019-01", "2020-12", ["Accueil des clients"]),
            new CvExperience("Aide-comptable", "Sotraco", "Douala", "2021-01", "", ["Saisie des factures sur Sage", "Rapprochements bancaires"]),
        ],
        Skills = ["Word", "Sage", "Excel"],
    };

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
            services.RemoveAll<ICvAssistant>();
            services.AddSingleton(_ => InterruptibleCvAssistant.Around(new ScriptedCvAssistant()));
        });
    }

    public async ValueTask DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task UC060_generates_a_tailored_cv_for_3_credits_with_the_score_before_and_after()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        var balance = await Balance(access);
        var cvId = Guid.CreateVersion7();

        using var requested = await Tailor(access, cvId, offerId, "tailor-1");
        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        Assert.Equal(3, (await Body(requested)).GetProperty("credits").GetInt32());
        Assert.Equal("generating", (await Get(access, cvId)).GetProperty("status").GetString());
        Assert.Equal(balance - 3, await Balance(access));

        Assert.Equal(1, await RunJobs());

        var cv = await Get(access, cvId);
        Assert.Equal("ready", cv.GetProperty("status").GetString());
        Assert.Equal("Comptable confirmé · Sotrac", cv.GetProperty("title").GetString());
        Assert.Equal("fr", cv.GetProperty("language").GetString());
        var document = cv.GetProperty("document");
        // UC-069 R2, R6 : le poste visé et un résumé ; l'ordre des postes ne change pas, les compétences demandées passent devant.
        Assert.Equal("Comptable confirmé", document.GetProperty("identity").GetProperty("headline").GetString());
        Assert.NotEqual("", document.GetProperty("summary").GetString());
        Assert.Equal(["Orange", "Sotraco"], document.GetProperty("experiences").EnumerateArray().Select(e => e.GetProperty("company").GetString()!).ToArray());
        Assert.Equal(["Sage", "Excel", "Word"], document.GetProperty("skills").EnumerateArray().Select(s => s.GetString()!).ToArray());
        Assert.True(cv.GetProperty("scoreAfter").GetInt32() >= cv.GetProperty("scoreBefore").GetInt32());
        Assert.Equal(balance - 3, await Balance(access));

        // R2 : le CV global ne change jamais.
        using var global = await Send(access, HttpMethod.Get, "/api/v1/me/cv");
        Assert.Equal("Assistante", (await Body(global)).GetProperty("document").GetProperty("identity").GetProperty("headline").GetString());
    }

    [Fact]
    public async Task UC097_translates_the_global_cv_into_a_new_cv_for_2_credits()
    {
        var access = await SignUpWithGlobalCv();
        var balance = await Balance(access);
        var id = Guid.CreateVersion7();

        using var requested = await Translate(access, id, null, "en");
        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        Assert.Equal($"/api/v1/me/tailored-cvs/{id}", requested.Headers.Location!.ToString());
        using var again = await Translate(access, id, null, "en");
        Assert.Equal((await Body(requested)).GetProperty("jobId").GetGuid(), (await Body(again)).GetProperty("jobId").GetGuid());
        Assert.Equal(balance - 2, await Balance(access));
        Assert.True((await Get(access, id)).GetProperty("isTranslation").GetBoolean());

        Assert.Equal(1, await RunJobs());

        var cv = await Get(access, id);
        Assert.Equal(("ready", "en", "Assistante (EN)"), (Text(cv, "status"), Text(cv, "language"), Text(cv, "title")));
        Assert.Equal(JsonValueKind.Null, cv.GetProperty("offerId").ValueKind);
        var document = cv.GetProperty("document");
        Assert.Equal(["Orange", "Sotraco"], document.GetProperty("experiences").EnumerateArray().Select(e => Text(e, "company")));
        Assert.Equal("Welcome of customers", document.GetProperty("experiences")[0].GetProperty("missions")[0].GetString());

        // R5 : ce CV ne vise aucune offre ; ni score, ni lettre, et rien n'est pris.
        using var score = await Send(access, HttpMethod.Post, $"/api/v1/me/tailored-cvs/{id}/score");
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "TAILORED_CV_WITHOUT_OFFER"), (score.StatusCode, Text(await Body(score), "code")));
        using var letter = await Send(access, HttpMethod.Post, $"/api/v1/me/tailored-cvs/{id}/letter", """{"tone":"formal"}""", "letter-1");
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "TAILORED_CV_WITHOUT_OFFER"), (letter.StatusCode, Text(await Body(letter), "code")));
        Assert.Equal(balance - 2, await Balance(access));

        // R2 : l'original ne change pas ; il est dans la liste et se télécharge.
        using var global = await Send(access, HttpMethod.Get, "/api/v1/me/cv");
        Assert.Equal("Accueil des clients", (await Body(global)).GetProperty("document").GetProperty("experiences")[0].GetProperty("missions")[0].GetString());
        using var listed = await Send(access, HttpMethod.Get, "/api/v1/me/tailored-cvs");
        var summary = Assert.Single((await Body(listed)).EnumerateArray());
        Assert.Equal((true, "en"), (summary.GetProperty("isTranslation").GetBoolean(), Text(summary, "language")));
        using var pdf = await Send(access, HttpMethod.Get, $"/api/v1/me/tailored-cvs/{id}/document.pdf?template=classic&format=africa_en&showPhoto=false&language=en");
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
    }

    [Fact]
    public async Task UC097_translates_a_tailored_cv_for_the_same_offer()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        await AddCredits(20);
        var source = Guid.CreateVersion7();
        using (await Tailor(access, source, offerId, "tailor-1"))
        {
        }

        var id = Guid.CreateVersion7();
        using var early = await Translate(access, id, source, "en");
        Assert.Equal("TAILORED_CV_NOT_READY", Text(await Body(early), "code"));
        await RunJobs();

        using var same = await Translate(access, id, source, "fr");
        Assert.Equal((HttpStatusCode.UnprocessableEntity, "CV_ALREADY_IN_LANGUAGE"), (same.StatusCode, Text(await Body(same), "code")));
        using var requested = await Translate(access, id, source, "en");
        Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        await RunJobs();

        var cv = await Get(access, id);
        Assert.Equal(("ready", "en", "Comptable confirmé · Sotrac (EN)"), (Text(cv, "status"), Text(cv, "language"), Text(cv, "title")));
        Assert.Equal(offerId, cv.GetProperty("offerId").GetGuid());
        // UC-091 R1 : l'offre est en français, c'est le CV français qui est à envoyer.
        using var applications = await Send(access, HttpMethod.Get, "/api/v1/me/applications");
        Assert.Equal(source, Assert.Single((await Body(applications)).GetProperty("toSend").EnumerateArray()).GetProperty("tailoredCvId").GetGuid());
    }

    [Fact]
    public async Task UC097_a_failed_translation_gives_the_credits_back_and_a_stranger_finds_nothing()
    {
        var access = await SignUpWithGlobalCv();
        var balance = await Balance(access);
        ((InterruptibleCvAssistant)_factory.Services.GetRequiredService<ICvAssistant>()).Down.Add(nameof(ICvAssistant.Translate));
        var id = Guid.CreateVersion7();
        using var requested = await Translate(access, id, null, "en");
        await RunJobs();

        Assert.Equal("failed", Text(await Get(access, id), "status"));
        Assert.Equal(balance, await Balance(access));
        using var unknown = await Translate(access, Guid.CreateVersion7(), Guid.CreateVersion7(), "en");
        Assert.Equal((HttpStatusCode.NotFound, "TAILORED_CV_NOT_FOUND"), (unknown.StatusCode, Text(await Body(unknown), "code")));
    }

    [Fact]
    public async Task UC060_the_same_id_and_key_return_the_same_generation_once()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        var balance = await Balance(access);
        var cvId = Guid.CreateVersion7();

        using var first = await Tailor(access, cvId, offerId, "tailor-same");
        using var again = await Tailor(access, cvId, offerId, "tailor-same");

        Assert.Equal(HttpStatusCode.Accepted, again.StatusCode);
        Assert.Equal((await Body(first)).GetProperty("jobId").GetGuid(), (await Body(again)).GetProperty("jobId").GetGuid());
        Assert.Equal(balance - 3, await Balance(access));
    }

    [Fact]
    public async Task UC060_refuses_without_enough_credits_without_a_global_cv_or_before_the_offer_is_read()
    {
        var access = await SignUpWithGlobalCv();
        var reading = Guid.CreateVersion7();
        using (await Send(access, HttpMethod.Post, "/api/v1/me/job-offers", JsonSerializer.Serialize(new { id = reading, text = OfferText })))
        {
        }

        using var notReady = await Tailor(access, Guid.CreateVersion7(), reading, "tailor-early");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, notReady.StatusCode);
        Assert.Equal("JOB_OFFER_NOT_READY", (await Body(notReady)).GetProperty("code").GetString());

        await RunJobs();
        using (await Tailor(access, Guid.CreateVersion7(), reading, "tailor-a"))
        {
            await RunJobs();
        }

        using var poor = await Tailor(access, Guid.CreateVersion7(), reading, "tailor-b");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, poor.StatusCode);
        Assert.Equal("INSUFFICIENT_CREDITS", (await Body(poor)).GetProperty("code").GetString());

        var other = await SignUp("698765432");
        await Relay();
        var otherOffer = await ReadyOffer(other);
        using var noCv = await Tailor(other, Guid.CreateVersion7(), otherOffer, "tailor-c");
        Assert.Equal(HttpStatusCode.NotFound, noCv.StatusCode);
        Assert.Equal("GLOBAL_CV_NOT_FOUND", (await Body(noCv)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task UC061_lists_renames_duplicates_downloads_and_deletes_a_tailored_cv()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        var cvId = Guid.CreateVersion7();
        using (await Tailor(access, cvId, offerId, "tailor-manage"))
        {
            await RunJobs();
        }

        var version = (await Get(access, cvId)).GetProperty("version").GetInt32();
        using var renamed = await Send(access, HttpMethod.Put, $"/api/v1/me/tailored-cvs/{cvId}/title",
            JsonSerializer.Serialize(new { version, title = "Sotrac, poste de comptable" }));
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        Assert.Equal(version + 1, (await Body(renamed)).GetProperty("version").GetInt32());
        using var stale = await Send(access, HttpMethod.Put, $"/api/v1/me/tailored-cvs/{cvId}/title",
            JsonSerializer.Serialize(new { version, title = "Autre" }));
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);

        _time.Advance(TimeSpan.FromMinutes(1));
        var copyId = Guid.CreateVersion7();
        using var copied = await Send(access, HttpMethod.Post, $"/api/v1/me/tailored-cvs/{cvId}/copies", JsonSerializer.Serialize(new { id = copyId }));
        Assert.Equal(HttpStatusCode.Created, copied.StatusCode);

        using var list = await Send(access, HttpMethod.Get, "/api/v1/me/tailored-cvs");
        var cards = (await Body(list)).EnumerateArray().ToList();
        Assert.Equal([copyId, cvId], cards.Select(card => card.GetProperty("id").GetGuid()));
        Assert.All(cards, card => Assert.Equal("ready", card.GetProperty("status").GetString()));
        Assert.Equal("Sotrac, poste de comptable", cards[0].GetProperty("title").GetString());

        using var pdf = await Send(access, HttpMethod.Get, $"/api/v1/me/tailored-cvs/{copyId}/document.pdf?template=classic&format=africa_fr&showPhoto=false&language=fr");
        Assert.Equal(HttpStatusCode.OK, pdf.StatusCode);
        Assert.Equal("application/pdf", pdf.Content.Headers.ContentType?.MediaType);

        using var deleted = await Send(access, HttpMethod.Delete, $"/api/v1/me/tailored-cvs/{cvId}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        using var gone = await Send(access, HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}");
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
        Assert.Equal("ready", (await Get(access, copyId)).GetProperty("status").GetString());
    }

    // Une copie est gratuite : sans borne, un seul compte remplirait la base et son export (UC-107).
    [Fact]
    public async Task UC061_free_copies_stop_when_the_account_has_200_tailored_cvs()
    {
        var access = await SignUpWithGlobalCv();
        var cvId = Guid.CreateVersion7();
        using (await Tailor(access, cvId, await ReadyOffer(access), "tailor-many"))
        {
            await RunJobs();
        }

        using (var scope = _factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<CvIaDbContext>().Database.ExecuteSqlAsync(
                $"""
                INSERT INTO tailored_cvs (id, user_id, offer_id, job_id, title, created_at, version)
                SELECT gen_random_uuid(), user_id, offer_id, NULL, title, created_at, 0 FROM tailored_cvs, generate_series(1, 198)
                """, TestContext.Current.CancellationToken);
        }

        Task<HttpResponseMessage> Copy() => Send(
            access, HttpMethod.Post, $"/api/v1/me/tailored-cvs/{cvId}/copies", JsonSerializer.Serialize(new { id = Guid.CreateVersion7() }));
        using var last = await Copy();
        using var refused = await Copy();

        Assert.Equal(HttpStatusCode.Created, last.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Equal("TAILORED_CV_COPIES_LIMIT", (await Body(refused)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task UC061_a_tailored_cv_of_another_account_is_not_found()
    {
        var owner = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(owner);
        var cvId = Guid.CreateVersion7();
        using (await Tailor(owner, cvId, offerId, "tailor-owner"))
        {
            await RunJobs();
        }

        var stranger = await SignUp("698765432");
        foreach (var (method, url) in new[]
        {
            (HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}"),
            (HttpMethod.Delete, $"/api/v1/me/tailored-cvs/{cvId}"),
            (HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}/document.pdf?template=classic&format=africa_fr&showPhoto=false&language=fr"),
        })
        {
            using var response = await Send(stranger, method, url);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        using var copy = await Send(stranger, HttpMethod.Post, $"/api/v1/me/tailored-cvs/{cvId}/copies", JsonSerializer.Serialize(new { id = Guid.CreateVersion7() }));
        Assert.Equal(HttpStatusCode.NotFound, copy.StatusCode);
    }

    [Fact]
    public async Task UC068_compares_the_offer_asks_what_is_missing_and_a_yes_enters_the_global_cv()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        var balance = await Balance(access);
        Assert.Equal("none", (await Comparison(access, offerId)).GetProperty("status").GetString());

        using (var requested = await Compare(access, offerId))
        {
            Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        }

        Assert.Equal("comparing", (await Comparison(access, offerId)).GetProperty("status").GetString());
        // R1 : demandée deux fois, la même comparaison, une seule tâche.
        using (await Compare(access, offerId))
        {
        }

        Assert.Equal(1, await RunJobs());
        var ready = await Comparison(access, offerId);
        Assert.Equal("ready", ready.GetProperty("status").GetString());
        Assert.Equal(["Orange", "Sotraco"], Texts(ready, "places"));
        var demands = ready.GetProperty("demands").EnumerateArray().ToList();
        Assert.Equal(["Sage", "Excel", "Fiscalité"], demands.Select(d => d.GetProperty("label").GetString()!));
        Assert.True(demands[0].GetProperty("isFound").GetBoolean());
        Assert.False(demands[2].GetProperty("isFound").GetBoolean());

        using (var answered = await Answer(access, offerId, "Fiscalité", "some", "Sotraco"))
        {
            Assert.Equal(HttpStatusCode.OK, answered.StatusCode);
            Assert.True((await Body(answered)).GetProperty("isGlobalCvEnriched").GetBoolean());
        }

        // R5 : la phrase et la compétence sont au CV global, et la comparaison n'est pas à refaire.
        using var global = await Send(access, HttpMethod.Get, "/api/v1/me/cv");
        var document = (await Body(global)).GetProperty("document");
        Assert.Contains("Aide sur : fiscalité", Texts(document.GetProperty("experiences")[1], "missions"));
        Assert.Contains("Fiscalité", Texts(document, "skills"));
        var after = await Comparison(access, offerId);
        Assert.Equal("ready", after.GetProperty("status").GetString());
        Assert.Equal("some", after.GetProperty("answers")[0].GetProperty("level").GetString());
        Assert.Equal(balance, await Balance(access));

        // UC-069 R10 : le CV adapté dit d'où vient la ligne, et le score « avant » est celui d'avant la réponse.
        var cvId = Guid.CreateVersion7();
        using (await Tailor(access, cvId, offerId, "tailor-answers"))
        {
            await RunJobs();
        }

        var cv = await Get(access, cvId);
        Assert.Contains(cv.GetProperty("changes").EnumerateArray(), c => c.GetProperty("answer").GetString() == "some" && Texts(c, "before").Length == 0);
        Assert.True(cv.GetProperty("scoreAfter").GetInt32() > cv.GetProperty("scoreBefore").GetInt32());
        Assert.Equal("Assistante", cv.GetProperty("original").GetProperty("identity").GetProperty("headline").GetString());

        // UC-067 : ce CV a déjà tout ce que contient le CV global.
        using var updates = await Send(access, HttpMethod.Get, "/api/v1/me/tailored-cvs/updates");
        Assert.Empty((await Body(updates)).EnumerateArray());
    }

    [Fact]
    public async Task UC068_an_edited_cv_makes_the_comparison_outdated_and_wrong_answers_are_refused()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        using (var early = await Answer(access, offerId, "Fiscalité", "often", ""))
        {
            Assert.Equal("OFFER_COMPARISON_NOT_READY", (await Body(early)).GetProperty("code").GetString());
        }

        using (await Compare(access, offerId))
        {
            await RunJobs();
        }

        using (var wrong = await Answer(access, offerId, "Fiscalité", "often", "Entreprise inconnue"))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, wrong.StatusCode);
            Assert.Equal("OFFER_ANSWERS_INVALID", (await Body(wrong)).GetProperty("code").GetString());
        }

        using (var other = await Answer(access, offerId, "Fiscalité", "often", "Sotraco", "Une phrase jamais affichée"))
        {
            Assert.Equal(HttpStatusCode.Conflict, other.StatusCode);
            Assert.Equal("OFFER_COMPARISON_OUTDATED", (await Body(other)).GetProperty("code").GetString());
        }

        using (var empty = await Send(access, HttpMethod.Put, $"/api/v1/me/job-offers/{offerId}/answers", """{"answers":[null]}"""))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, empty.StatusCode);
        }

        using var global = await Send(access, HttpMethod.Get, "/api/v1/me/cv");
        var body = await Body(global);
        using (await Send(access, HttpMethod.Put, "/api/v1/me/cv", JsonSerializer.Serialize(new
        {
            version = body.GetProperty("version").GetInt32(),
            document = GlobalCv with { Skills = ["Word", "Sage", "Excel", "Fiscalité"] },
        }, JsonSerializerOptions.Web)))
        {
        }

        Assert.Equal("outdated", (await Comparison(access, offerId)).GetProperty("status").GetString());
        using (var late = await Answer(access, offerId, "Fiscalité", "never", ""))
        {
            Assert.Equal("OFFER_COMPARISON_OUTDATED", (await Body(late)).GetProperty("code").GetString());
        }

        using (await Compare(access, offerId))
        {
            await RunJobs();
        }

        Assert.All((await Comparison(access, offerId)).GetProperty("demands").EnumerateArray(), d => Assert.True(d.GetProperty("isFound").GetBoolean()));
    }

    [Fact]
    public async Task UC068_the_comparison_of_another_account_is_not_found()
    {
        var owner = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(owner);
        using (await Compare(owner, offerId))
        {
            await RunJobs();
        }

        var stranger = await SignUp("698765432");
        using var read = await Send(stranger, HttpMethod.Get, $"/api/v1/me/job-offers/{offerId}/comparison");
        using var compare = await Compare(stranger, offerId);
        using var answer = await Answer(stranger, offerId, "Fiscalité", "often", "");
        Assert.Equal(
            [HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.NotFound], new[] { read.StatusCode, compare.StatusCode, answer.StatusCode });
    }

    [Fact]
    public async Task UC094_the_score_shows_the_proofs_before_and_after_and_follows_the_edited_cv_for_free()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        using (await Compare(access, offerId))
        {
            await RunJobs();
        }

        // R2 à R5, page de l'offre : Sage sert dans une mission, Excel est seulement cité, 6 ans pour 3 demandés, pas de diplôme.
        var offerScore = (await Comparison(access, offerId)).GetProperty("score");
        Assert.Equal(["proven", "partial", "absent"], offerScore.GetProperty("demands").EnumerateArray().Select(d => d.GetProperty("level").GetString()));
        Assert.Equal("Saisie des factures sur Sage", offerScore.GetProperty("demands")[0].GetProperty("proof").GetString());
        Assert.Equal(20, offerScore.GetProperty("parts")[1].GetProperty("points").GetInt32());
        Assert.Equal(0, offerScore.GetProperty("parts")[2].GetProperty("points").GetInt32());

        var cvId = Guid.CreateVersion7();
        using (await Tailor(access, cvId, offerId, "tailor-score"))
        {
            await RunJobs();
        }

        var balance = await Balance(access);
        var score = await Score(access, cvId);
        Assert.Equal("ready", score.GetProperty("status").GetString());
        Assert.Equal(offerScore.GetProperty("value").GetInt32(), score.GetProperty("before").GetProperty("value").GetInt32());
        var cv = await Get(access, cvId);
        Assert.Equal(score.GetProperty("after").GetProperty("value").GetInt32(), cv.GetProperty("scoreAfter").GetInt32());

        // Une copie garde le score de l'original.
        var copyId = Guid.CreateVersion7();
        using (await Send(access, HttpMethod.Post, $"/api/v1/me/tailored-cvs/{cvId}/copies", JsonSerializer.Serialize(new { id = copyId })))
        {
            Assert.Equal("ready", (await Score(access, copyId)).GetProperty("status").GetString());
        }

        // Le CV change : le score « après » est à refaire, le dernier reste lisible.
        var document = cv.GetProperty("document").GetRawText().Replace("Rapprochements bancaires", "Rapprochements bancaires sur Excel", StringComparison.Ordinal);
        using (var edited = await Send(access, HttpMethod.Put, $"/api/v1/me/tailored-cvs/{cvId}/document", $$"""{"version":{{cv.GetProperty("version").GetInt32()}},"document":{{document}}}"""))
        {
            Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        }

        Assert.Equal(JsonValueKind.Null, (await Get(access, cvId)).GetProperty("scoreAfter").ValueKind);
        var outdated = await Score(access, cvId);
        Assert.Equal(("outdated", cv.GetProperty("scoreAfter").GetInt32()), (outdated.GetProperty("status").GetString(), outdated.GetProperty("lastValue").GetInt32()));
        using (var requested = await RequestScore(access, cvId))
        {
            Assert.Equal(HttpStatusCode.Accepted, requested.StatusCode);
        }

        Assert.Equal(1, await RunJobs());
        var improved = await Score(access, cvId);
        Assert.Equal("proven", improved.GetProperty("after").GetProperty("demands")[1].GetProperty("level").GetString());
        Assert.Equal(improved.GetProperty("after").GetProperty("value").GetInt32(), (await Get(access, cvId)).GetProperty("scoreAfter").GetInt32());
        Assert.Equal(balance, await Balance(access));

        var stranger = await SignUp("698765432");
        using var read = await Send(stranger, HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}/score");
        using var asked = await RequestScore(stranger, cvId);
        Assert.Equal([HttpStatusCode.NotFound, HttpStatusCode.NotFound], new[] { read.StatusCode, asked.StatusCode });
    }

    [Fact]
    public async Task UC094_R9_without_the_assistant_there_is_no_number_and_the_tailored_cv_stays()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        var assistant = (InterruptibleCvAssistant)_factory.Services.GetRequiredService<ICvAssistant>();
        assistant.Down.Add(nameof(ICvAssistant.Judge));
        var cvId = Guid.CreateVersion7();
        using (await Tailor(access, cvId, offerId, "tailor-no-score"))
        {
            await RunJobs();
        }

        var cv = await Get(access, cvId);
        Assert.Equal(("ready", JsonValueKind.Null), (cv.GetProperty("status").GetString(), cv.GetProperty("scoreAfter").ValueKind));
        Assert.Equal("none", (await Score(access, cvId)).GetProperty("status").GetString());

        using (await RequestScore(access, cvId))
        {
            await RunJobs();
        }

        var failed = await Score(access, cvId);
        Assert.Equal(("failed", JsonValueKind.Null), (failed.GetProperty("status").GetString(), failed.GetProperty("lastValue").ValueKind));

        assistant.Down.Clear();
        using (await RequestScore(access, cvId))
        {
            await RunJobs();
        }

        Assert.Equal("ready", (await Score(access, cvId)).GetProperty("status").GetString());
    }

    private Task<HttpResponseMessage> RequestScore(string access, Guid cvId) => Send(access, HttpMethod.Post, $"/api/v1/me/tailored-cvs/{cvId}/score");

    private async Task<JsonElement> Score(string access, Guid cvId)
    {
        using var response = await Send(access, HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}/score");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Body(response);
    }

    [Fact]
    public async Task UC069_R9_shows_the_steps_done_without_any_text_and_refuses_to_delete_before_the_end()
    {
        var access = await SignUpWithGlobalCv();
        var offerId = await ReadyOffer(access);
        var cvId = Guid.CreateVersion7();
        using (await Tailor(access, cvId, offerId, "tailor-progress"))
        {
        }

        Assert.Empty((await Get(access, cvId)).GetProperty("progress").GetProperty("steps").EnumerateArray());
        await SaveStep(access, cvId, TailoringSteps.Profile);
        await SaveStep(access, cvId, TailoringSteps.Experiences);
        var progress = (await Get(access, cvId)).GetProperty("progress");
        Assert.Equal(["profile", "experiences"], Texts(progress, "steps"));
        // Aucun texte avant le débit : il se lirait, puis la tâche échouerait et les crédits reviendraient.
        Assert.Equal(["steps"], progress.EnumerateObject().Select(p => p.Name));

        // Une nouvelle tentative repart de la première étape.
        await SaveStep(access, cvId, TailoringSteps.Profile);
        Assert.Equal(["profile"], Texts((await Get(access, cvId)).GetProperty("progress"), "steps"));

        // Le travail est commencé : supprimer ne rend pas les crédits.
        using (var deleted = await Send(access, HttpMethod.Delete, $"/api/v1/me/tailored-cvs/{cvId}"))
        {
            Assert.Equal(HttpStatusCode.UnprocessableEntity, deleted.StatusCode);
        }

        await RunJobs();
        var ready = await Get(access, cvId);
        Assert.Equal("ready", ready.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, ready.GetProperty("progress").ValueKind);
    }

    private async Task SaveStep(string access, Guid cvId, string step)
    {
        using var me = await Send(access, HttpMethod.Get, "/api/v1/me");
        var userId = (await Body(me)).GetProperty("id").GetGuid();
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<ICommandDispatcher>().Send(
            new SaveTailoringProgressCommand(userId, cvId, step), TestContext.Current.CancellationToken);
    }

    private static string[] Texts(JsonElement element, string property) =>
        element.GetProperty(property).EnumerateArray().Select(item => item.GetString()!).ToArray();

    private Task<HttpResponseMessage> Compare(string access, Guid offerId) =>
        Send(access, HttpMethod.Post, $"/api/v1/me/job-offers/{offerId}/comparison", JsonSerializer.Serialize(new { language = "fr" }));

    private async Task<JsonElement> Comparison(string access, Guid offerId)
    {
        using var response = await Send(access, HttpMethod.Get, $"/api/v1/me/job-offers/{offerId}/comparison");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Body(response);
    }

    /// <summary>Répond avec la phrase affichée, comme l'écran.</summary>
    private async Task<HttpResponseMessage> Answer(string access, Guid offerId, string demand, string level, string place, string? statement = null)
    {
        if (statement is null)
        {
            using var read = await Send(access, HttpMethod.Get, $"/api/v1/me/job-offers/{offerId}/comparison");
            var shown = read.StatusCode != HttpStatusCode.OK
                ? default
                : (await Body(read)).GetProperty("demands").EnumerateArray().FirstOrDefault(d => d.GetProperty("label").GetString() == demand);
            statement = shown.ValueKind == JsonValueKind.Undefined ? "" : shown.GetProperty(level == "some" ? "helpStatement" : "statement").GetString();
        }

        return await Send(
            access, HttpMethod.Put, $"/api/v1/me/job-offers/{offerId}/answers",
            JsonSerializer.Serialize(new { answers = new[] { new { demand, level, place, statement } } }));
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

    private Task<HttpResponseMessage> Tailor(string access, Guid cvId, Guid offerId, string key) =>
        Send(access, HttpMethod.Post, "/api/v1/me/tailored-cvs", JsonSerializer.Serialize(new { id = cvId, offerId, language = "fr" }), key);

    private Task<HttpResponseMessage> Translate(string access, Guid id, Guid? tailoredCvId, string language) => Send(
        access, HttpMethod.Post, "/api/v1/me/cv-translations", JsonSerializer.Serialize(new { id, tailoredCvId, language }), $"translate-{id}");

    private static string? Text(JsonElement element, string name) => element.GetProperty(name).GetString();

    private async Task AddCredits(int credits)
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<CvIaDbContext>().Database.ExecuteSqlAsync(
            $"UPDATE credit_balances SET available = {credits}", TestContext.Current.CancellationToken);
    }

    private async Task<JsonElement> Get(string access, Guid cvId)
    {
        using var cv = await Send(access, HttpMethod.Get, $"/api/v1/me/tailored-cvs/{cvId}");
        Assert.Equal(HttpStatusCode.OK, cv.StatusCode);
        return await Body(cv);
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