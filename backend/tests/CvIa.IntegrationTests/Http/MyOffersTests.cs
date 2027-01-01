using System.Net;
using System.Text.Json;

using CvIa.Application.JobSearches.Ports;
using CvIa.Infrastructure.JobApplications;
using CvIa.Infrastructure.Notifications.Daily;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CvIa.IntegrationTests.Http;

/// <summary>UC-113 en E2E : un seul tableau, de l'annonce trouvée à la réponse. Fournisseur et assistant scriptés, sans réseau.</summary>
public sealed class MyOffersTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Offers = "/api/v1/me/offers";
    private static readonly DateTimeOffset Start = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private const string GivenOffer = """
        Comptable confirmé
        Entreprise : Sotrac
        Lieu : Douala
        La société recrute un comptable pour son siège.
        - Tenir la comptabilité générale
        - Préparer les déclarations fiscales
        Compétences : Sage, Excel, fiscalité
        Contact : recrutement@sotrac.cm
        Date limite : 2027-01-15
        """;

    private CandidateApi _api = null!;

    public async ValueTask InitializeAsync()
    {
        _api = await CandidateApi.Start(postgres, Start);
        // Le worker horaire est arrêté : sans budget lu, aucune recherche n'est ouverte (UC-121 R10).
        await _api.Factory.Services.GetRequiredService<IProviderBudgetRefresh>().Refresh(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync() => await _api.DisposeAsync();

    [Fact]
    public async Task UC113_R1_an_offer_goes_from_found_to_answered_on_the_same_line()
    {
        var access = await Candidate();
        Assert.Empty(await List(access));
        var searchId = await Search(access, "Douala");

        var found = await List(access);
        Assert.Equal(3, found.Count);
        var offer = found.Single(o => Text(o, "title") == "Aide-comptable");
        Assert.Equal(("search", "new", "CM", "Douala", "very_close"), (Text(offer, "origin"), Text(offer, "step"), Text(offer, "countryCode"), Text(offer, "location"), Text(offer, "level")));
        Assert.Equal((searchId, false, "2026-12-19", "emplois.exemple.test"), (offer.GetProperty("searchId").GetGuid(), offer.GetProperty("isOpened").GetBoolean(), Text(offer, "postedOn"), Text(offer, "source")));
        var id = offer.GetProperty("id").GetGuid();

        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"/api/v1/me/job-searches/{searchId}/results/{id}/offer");
        await _api.RunJobs();
        Assert.Equal(("new", true), await StepOf(access, id));

        var cvId = await TailoredCv(access, id);
        Assert.Equal(("to_send", true), await StepOf(access, id));
        Assert.Equal(cvId, (await Line(access, id)).GetProperty("tailoredCvId").GetGuid());

        var applicationId = await Apply(access, id, cvId);
        Assert.Equal(("sent", true), await StepOf(access, id));
        var application = (await Line(access, id)).GetProperty("application");
        Assert.Equal((applicationId, "sent", false), (application.GetProperty("id").GetGuid(), Text(application, "stage"), application.GetProperty("isFollowUpDue").GetBoolean()));

        await _api.Expect(
            HttpStatusCode.OK, access, HttpMethod.Post, $"/api/v1/me/applications/{applicationId}/steps",
            new { id = Guid.CreateVersion7(), step = "interview", occursAt = "2027-01-04T09:00:00Z" });
        Assert.Equal(("answered", true), await StepOf(access, id));
        Assert.StartsWith("2027-01-04T09:00:00", Text((await Line(access, id)).GetProperty("application"), "interviewAt"), StringComparison.Ordinal);
        Assert.Equal(3, (await List(access)).Count);
    }

    [Fact]
    public async Task UC113_R2_an_offer_given_by_the_candidate_is_in_the_table_once_read()
    {
        var access = await Candidate();
        var id = await Given(access);

        var offer = Assert.Single(await List(access));
        Assert.Equal((id, "own", "new", "Comptable confirmé", "Sotrac"), (offer.GetProperty("id").GetGuid(), Text(offer, "origin"), Text(offer, "step"), Text(offer, "title"), Text(offer, "company")));
        Assert.Equal(("2027-01-15", "", ""), (Text(offer, "deadline"), Text(offer, "countryCode"), Text(offer, "url")));
    }

    [Fact]
    public async Task UC113_R3_two_given_offers_with_the_same_address_to_apply_keep_their_two_lines()
    {
        var access = await Candidate();
        await Given(access);
        await Given(access);
        await _api.Sql("""UPDATE job_offer_sheets SET sheet = jsonb_set(sheet, '{{contact,url}}', '"https://sotrac.exemple.test/emplois"')""");

        var offers = await List(access);
        Assert.Equal(2, offers.Count);
        Assert.All(offers, o => Assert.Equal(("https://sotrac.exemple.test/emplois", "sotrac.exemple.test"), (Text(o, "url"), Text(o, "source"))));
    }

    [Fact]
    public async Task UC113_R3_a_new_search_adds_its_offers_and_the_same_ad_has_one_line()
    {
        var access = await Candidate();
        await Search(access, "Douala");
        await Search(access, "Yaoundé");
        Assert.Equal(6, (await List(access)).Count);

        // La même annonce, gardée par une ancienne recherche faite avant UC-112.
        await _api.Sql("""
            UPDATE job_search_results SET posting = jsonb_set(posting, '{{url}}', '"https://emplois.exemple.test/meme"') WHERE posting->>'title' = 'Aide-comptable'
            """);
        Assert.Equal(5, (await List(access)).Count);
    }

    [Fact]
    public async Task UC113_the_offers_of_an_alert_are_in_the_table_and_a_search_does_not_sell_them_again()
    {
        var access = await Candidate();
        await _api.Sql("""
            UPDATE prepared_countries SET ready_since = now() WHERE country_code = 'CM';
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2411', 'Comptable', 'Accountant');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at) VALUES ('comptable', '2411', 'seed', now());
            """);
        await _api.Expect(
            HttpStatusCode.OK, access, HttpMethod.Put, $"/api/v1/me/job-alerts/{Guid.CreateVersion7()}",
            new { job = "Comptable", town = "Douala", contractType = "", minLevel = "close" });
        var night = DateOnly.FromDateTime(Start.UtcDateTime);
        await _api.NightPostings(1, "Aide-comptable", night);
        await _api.NightPostings(1, "Comptable", night, "Saisie sur Sage.");
        await _api.Factory.Services.GetRequiredService<DailyNoticeRunner>().RunOnce(TestContext.Current.CancellationToken);

        var received = await List(access);
        Assert.Equal(["Aide-comptable", "Comptable"], received.Select(o => Text(o, "title")).Order());
        Assert.All(received, o => Assert.Equal(("alert", "CM", "new"), (Text(o, "origin"), Text(o, "countryCode"), Text(o, "step"))));

        await _api.NightPostings(1, "Aide-comptable principal", night);
        var id = Guid.CreateVersion7();
        var search = await _api.Expect(
            HttpStatusCode.Created, access, HttpMethod.Post, "/api/v1/me/job-searches",
            new { id, job = "Comptable", town = "Douala", countryCode = "CM", offers = 10, language = "fr" }, $"cle-{id}");

        Assert.Equal(["Aide-comptable principal"], search.GetProperty("offers").EnumerateArray().Select(o => Text(o, "title")));
        Assert.Equal(1, search.GetProperty("price").GetInt32());
        Assert.Equal(3, (await List(access)).Count);
    }

    [Fact]
    public async Task UC113_R6_an_offer_taken_out_stays_out_and_nothing_else_is_deleted()
    {
        var access = await Candidate();
        var searchId = await Search(access, "Douala");
        var id = (await List(access)).Single(o => Text(o, "title") == "Chauffeur livreur").GetProperty("id").GetGuid();
        var given = await Given(access);
        var cvId = await TailoredCv(access, given);
        var applicationId = await Apply(access, given, cvId);

        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"{Offers}/{id}");
        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"{Offers}/{id}");
        await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"{Offers}/{given}");

        Assert.Equal(["Agent administratif", "Aide-comptable"], (await List(access)).Select(o => Text(o, "title")).Order());
        // Ce qui a été payé et ce qui a été envoyé restent.
        var search = await _api.Read(access, $"/api/v1/me/job-searches/{searchId}");
        Assert.Equal((3, 2), (search.GetProperty("offers").GetArrayLength(), search.GetProperty("price").GetInt32()));
        await _api.Read(access, $"/api/v1/me/applications/{applicationId}");
        await _api.Read(access, $"/api/v1/me/tailored-cvs/{cvId}");
    }

    [Fact]
    public async Task UC113_an_offer_belongs_to_its_owner()
    {
        var access = await Candidate();
        await Search(access, "Douala");
        var id = (await List(access))[0].GetProperty("id").GetGuid();
        var given = await Given(access);
        var stranger = await _api.SignUpWithGlobalCv("699999999");

        Assert.Empty(await List(stranger));
        await _api.Refused(HttpStatusCode.NotFound, "JOB_OFFER_NOT_FOUND", stranger, HttpMethod.Delete, $"{Offers}/{id}");
        await _api.Refused(HttpStatusCode.NotFound, "JOB_OFFER_NOT_FOUND", stranger, HttpMethod.Delete, $"{Offers}/{given}");
        await _api.Refused(HttpStatusCode.NotFound, "JOB_OFFER_NOT_FOUND", access, HttpMethod.Delete, $"{Offers}/{Guid.CreateVersion7()}");
        Assert.Equal(4, (await List(access)).Count);
    }

    [Fact]
    public async Task UC113_R5_an_offer_never_opened_leaves_after_60_days_and_the_others_stay()
    {
        var access = await Candidate();
        var searchId = await Search(access, "Douala");
        var lines = await List(access);
        var opened = lines.Single(o => Text(o, "title") == "Aide-comptable").GetProperty("id").GetGuid();
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, $"/api/v1/me/job-searches/{searchId}/results/{opened}/offer");
        await _api.RunJobs();
        foreach (var taken in lines.Where(o => Text(o, "title") != "Agent administratif"))
        {
            await _api.Expect(HttpStatusCode.NoContent, access, HttpMethod.Delete, $"{Offers}/{taken.GetProperty("id").GetGuid()}");
        }

        _api.Time.Advance(TimeSpan.FromDays(61));
        await _api.Factory.Services.GetRequiredService<ExpiredContactsPurger>().RunOnce(TestContext.Current.CancellationToken);

        // Il ne reste que l'offre ouverte, toujours retirée du tableau : sa ligne ne revient pas.
        Assert.Equal([opened], await _api.Db(db => db.HiddenOffers.Select(h => h.OfferId).ToListAsync(TestContext.Current.CancellationToken)));
        Assert.Equal([opened], await _api.Db(db => db.JobOffers.Select(o => o.Id).ToListAsync(TestContext.Current.CancellationToken)));
        Assert.Equal(0, await _api.Db(db => db.JobSearchResults.CountAsync(TestContext.Current.CancellationToken)));
    }

    private async Task<string> Candidate()
    {
        var access = await _api.SignUpWithGlobalCv();
        await _api.Sql("UPDATE credit_balances SET available = 100");
        return access;
    }

    private async Task<Guid> Search(string access, string town)
    {
        var id = Guid.CreateVersion7();
        await _api.Expect(
            HttpStatusCode.Accepted, access, HttpMethod.Post, "/api/v1/me/job-searches",
            new { id, job = "Aide-comptable", town, countryCode = "CM", offers = 10, language = "fr" }, $"cle-{id}");
        // La recherche, puis le tri, une tâche à part (UC-121 R6).
        Assert.Equal(1, await _api.RunJobs());
        Assert.Equal(1, await _api.RunJobs());
        return id;
    }

    private async Task<Guid> Given(string access)
    {
        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, "/api/v1/me/job-offers", new { id, text = GivenOffer });
        Assert.Equal(1, await _api.RunJobs());
        return id;
    }

    private async Task<Guid> TailoredCv(string access, Guid offerId)
    {
        var id = Guid.CreateVersion7();
        await _api.Expect(HttpStatusCode.Accepted, access, HttpMethod.Post, "/api/v1/me/tailored-cvs", new { id, offerId, language = "fr" }, $"cle-{id}");
        Assert.Equal(1, await _api.RunJobs());
        Assert.Equal("ready", Text(await _api.Read(access, $"/api/v1/me/tailored-cvs/{id}"), "status"));
        return id;
    }

    private async Task<Guid> Apply(string access, Guid offerId, Guid tailoredCvId)
    {
        var id = Guid.CreateVersion7();
        await _api.Expect(
            HttpStatusCode.Created, access, HttpMethod.Post, "/api/v1/me/applications",
            new
            {
                id,
                offerId,
                tailoredCvId,
                sendId = Guid.CreateVersion7(),
                channel = "email",
                recipient = "recrutement@exemple.test",
                subject = "Candidature",
                body = "Voici mon CV.",
            });
        return id;
    }

    private async Task<List<JsonElement>> List(string access) => (await _api.Read(access, Offers)).EnumerateArray().ToList();

    private async Task<JsonElement> Line(string access, Guid id) => (await List(access)).Single(o => o.GetProperty("id").GetGuid() == id);

    private async Task<(string? Step, bool IsOpened)> StepOf(string access, Guid id)
    {
        var line = await Line(access, id);
        return (Text(line, "step"), line.GetProperty("isOpened").GetBoolean());
    }

    private static string? Text(JsonElement element, string name) => element.GetProperty(name).GetString();
}