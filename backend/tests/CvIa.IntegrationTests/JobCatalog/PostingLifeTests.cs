using System.Net;

using CvIa.Application.JobCatalog.Commands.RemoveCatalogPosting;
using CvIa.Application.JobCatalog.Commands.ReopenJobSource;
using CvIa.Application.JobCatalog.Queries.GetJobSource;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Logging;

namespace CvIa.IntegrationTests.JobCatalog;

/// <summary>UC-119 R12 et R13, UC-120 R9 à R11 et R13 : la vie des annonces, sur PostgreSQL réel et des sites simulés.</summary>
public sealed class PostingLifeTests(PostgresFixture postgres)
{
    private const string Host = "a.nuit.test";
    private const string Other = "b.nuit.test";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static void Feed(NightFixture night, string host, params string[] numbers)
    {
        var items = numbers.Select(n => ($"/job/{n}", $"Poste {n}")).ToArray();
        night.Site.Feed(host, items);
        foreach (var (path, title) in items)
        {
            night.Site.Structured(host, path, title);
        }
    }

    private static Task<long> Postings(NightFixture night) => night.Count("job_postings");

    private static async Task Nights(NightFixture night, int count)
    {
        for (var n = 0; n < count; n++)
        {
            night.NextNight();
            await night.Night();
        }
    }

    private static Task<string> Step(NightFixture night, Guid source) => night.Text($"""
        SELECT step FROM job_source_completed_steps WHERE source_id = '{source}' ORDER BY completed_at DESC LIMIT 1
        """);

    [Fact]
    public async Task UC120_R10_a_posting_leaves_the_day_after_its_last_day_and_is_counted()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Feed(night, Host, "1");
        await night.Night();

        // Parue le 8 janvier, sans date limite : ouverte jusqu'au 9 mars.
        night.Clock.Advance(TimeSpan.FromDays(58));
        await night.Night();
        var lastDay = await Postings(night);
        night.NextNight();
        await night.Night();

        Assert.Equal((1L, 0L), (lastDay, await Postings(night)));
        Assert.Equal(1, await night.Number(source, "removed", "2027-03-10"));
        Assert.Equal(0, await night.Count("job_posting_fingerprints"));
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, 1)]
    [InlineData(HttpStatusCode.Gone, 1)]
    [InlineData(HttpStatusCode.Forbidden, 1)]
    [InlineData(HttpStatusCode.OK, 2)]
    [InlineData(HttpStatusCode.InternalServerError, 2)]
    public async Task UC120_R11_a_posting_out_of_the_list_leaves_only_if_its_page_is_closed(HttpStatusCode answer, long left)
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Feed(night, Host, "1", "2");
        await night.Night();

        night.Site.Feed(Host, ("/job/2", "Poste 2"));
        if (answer != HttpStatusCode.OK)
        {
            night.Site.Answers[$"https://{Host}/job/1"] = answer;
        }

        await Nights(night, 1);

        Assert.Equal(left, await Postings(night));
        Assert.Equal(left == 1 ? 1 : 0, await night.Number(source, "removed", "2027-01-11"));
        Assert.Equal("active", await Step(night, source));
    }

    [Fact]
    public async Task UC120_R11_an_open_page_out_of_the_list_is_asked_the_first_night_then_once_a_week()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        Feed(night, Host, "1", "2");
        await night.Night();
        night.Site.Feed(Host, ("/job/2", "Poste 2"));
        var url = $"https://{Host}/job/1";

        await Nights(night, 1);
        var first = night.Site.Asked(url);
        await Nights(night, 6);
        var week = night.Site.Asked(url);
        await Nights(night, 1);

        Assert.Equal((2, 2, 3, 2L), (first, week, night.Site.Asked(url), await Postings(night)));
    }

    [Fact]
    public async Task UC120_R11_after_seven_nights_without_a_read_list_the_postings_of_a_source_leave()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Feed(night, Host, "1", "2");
        await night.Night();
        night.Site.Answers[$"https://{Host}/jobs.xml"] = HttpStatusCode.InternalServerError;

        await Nights(night, 6);
        var sixth = await Postings(night);
        await Nights(night, 1);

        Assert.Equal((2L, 0L), (sixth, await Postings(night)));
        Assert.Equal(0, await night.Count("source_pages"));
        Assert.Equal("broken", await Step(night, source));
    }

    [Fact]
    public async Task UC120_R13_an_empty_list_removes_nothing_and_a_success_starts_the_count_again()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Feed(night, Host, "1", "2");
        await night.Night();

        // 45 puis 0 : deux nuits vides, une bonne, deux vides.
        night.Site.Feed(Host);
        await Nights(night, 2);
        Feed(night, Host, "1", "2");
        await Nights(night, 1);
        night.Site.Feed(Host);
        await Nights(night, 2);
        var stillActive = await Step(night, source);
        await Nights(night, 1);

        Assert.Equal(("active", "broken", 2L), (stillActive, await Step(night, source), await Postings(night)));
        var asked = night.Site.Asked($"https://{Host}/jobs.xml");
        await Nights(night, 1);
        Assert.Equal(asked, night.Site.Asked($"https://{Host}/jobs.xml"));
        // Une étape de la nuit ne va pas au journal.
        Assert.Equal(0, await night.Count("admin_audit_entries WHERE action LIKE 'job_%'"));
    }

    [Fact]
    public async Task UC119_R13_a_stopped_source_keeps_its_postings_seven_days()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Feed(night, Host, "1");
        await night.Night();
        await night.Stop(source);

        await Nights(night, 7);
        var seventh = await Postings(night);
        await Nights(night, 1);

        Assert.Equal((1L, 0L), (seventh, await Postings(night)));
    }

    [Fact]
    public async Task UC119_R13_a_discarded_source_takes_the_postings_written_with_its_text_and_the_copies_are_read_again()
    {
        await using var night = await NightFixture.Start(postgres);
        var first = await night.Source(Host);
        await night.Source(Other);
        Feed(night, Host, "1", "2");
        await night.Night();
        // La seconde source recopie l'annonce 2, avec son propre contact.
        night.Site.Feed(Other, ("/job/2", "Poste 2"));
        night.Site.Structured(Other, "/job/2", "Poste 2", extra: "Un texte à elle");
        await Nights(night, 1);

        await night.Discard(first);

        Assert.Equal(0, await Postings(night));
        Assert.Equal(0, await night.Count($"source_pages WHERE source_id = '{first}'"));
        Assert.Equal(1, await night.Count("admin_audit_entries WHERE action = 'job_source.step'"));
        await Nights(night, 1);
        Assert.Equal("Poste 2", await night.Text("SELECT sheet ->> 'title' FROM job_posting_contents"));
        Assert.Equal(1, await night.Count("source_page_readings WHERE outcome = 'kept' AND reason IS NULL AND posting_id IS NOT NULL"));
    }

    [Fact]
    public async Task UC119_R13_discarding_a_source_that_only_copied_leaves_the_posting_of_the_other()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        var copying = await night.Source(Other);
        Feed(night, Host, "1");
        await night.Night();
        night.Site.Feed(Other, ("/job/1", "Poste 1"));
        night.Site.Structured(Other, "/job/1", "Poste 1");
        await Nights(night, 1);
        Assert.Equal(1, await night.Count("source_page_readings WHERE reason = 'copy' AND posting_id IS NOT NULL"));

        await night.Discard(copying);

        Assert.Equal((1L, 1L), (await Postings(night), await night.Count("source_pages")));
    }

    [Fact]
    public async Task UC120_R2_a_source_the_night_discards_loses_its_postings_and_the_screen_says_why()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        var other = await night.Source(Other);
        Feed(night, Host, "1");
        Feed(night, Other, "9");
        await night.Night();

        night.Site.Pages[$"https://{Host}/robots.txt"] = "User-agent: *\nDisallow: /";
        night.Site.Answers[$"https://{Other}/jobs.xml"] = HttpStatusCode.Forbidden;
        await Nights(night, 1);

        Assert.Equal(("discarded", "discarded", 0L), (await Step(night, source), await Step(night, other), await Postings(night)));
        Assert.Equal("forbidden", await night.Text($"SELECT verdict FROM job_source_robots WHERE source_id = '{source}'"));
        Assert.Equal(["robots_forbidden"], (await night.Ask(new GetJobSourceQuery(source))).Refusals);
        Assert.Equal(["site_blocked"], (await night.Ask(new GetJobSourceQuery(other))).Refusals);
        Assert.Equal(0, await night.Count("admin_audit_entries WHERE action LIKE 'job_%'"));

        // Remise à contrôler avec l'accord du site : le refus est levé.
        await night.Send(new ReopenJobSourceCommand(AdminApi.AdminId, other, "Accord du 10 janvier."));
        Assert.Empty((await night.Ask(new GetJobSourceQuery(other))).Refusals);
    }

    [Fact]
    public async Task UC119_R13_a_source_discarded_while_a_page_is_read_writes_nothing_more()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        night.Site.Feed(Host, ("/job/1", "Poste 1"));
        night.Site.Plain(Host, "/job/1", "Poste 1");
        night.Assistant.OnRead = async (_, _) =>
            await night.Discard(source);

        await night.Night();

        Assert.Equal((0L, 0L), (await Postings(night), await night.Count("source_pages")));
    }

    [Fact]
    public async Task UC119_R13_twenty_thousand_postings_leave_in_the_transaction_that_discards_their_source()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        await night.Api.Execute($"""
            CREATE TEMP TABLE made AS SELECT gen_random_uuid() AS posting, gen_random_uuid() AS page, n FROM generate_series(1, 20000) n;
            INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, visible_until)
            SELECT posting, 'CM', false, false, ARRAY['town:douala','word:poste'], '2027-03-01' FROM made;
            INSERT INTO job_posting_contents (posting_id, sheet, body, added_on)
            SELECT posting, jsonb_build_object('title', 'Poste ' || n), repeat('texte ', 200), '2027-01-09' FROM made;
            INSERT INTO job_posting_fingerprints (fingerprint, posting_id) SELECT 'f' || n, posting FROM made;
            INSERT INTO source_pages (id, source_id, url, list_hash, first_seen_on, last_seen_on)
            SELECT page, '{source}', 'https://{Host}/job/' || n, 'h', '2027-01-09', '2027-01-09' FROM made;
            INSERT INTO source_page_readings (page_id, night, list_hash, outcome, posting_id)
            SELECT page, '2027-01-09', 'h', 'kept', posting FROM made;
            ANALYZE;
            """);

        var watch = System.Diagnostics.Stopwatch.StartNew();
        await night.Discard(source);
        watch.Stop();
        TestContext.Current.TestOutputHelper!.WriteLine($"écart de 20 000 annonces : {watch.ElapsedMilliseconds} ms");

        Assert.Equal((0L, 0L), (await Postings(night), await night.Count("source_pages")));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), watch.Elapsed.ToString());
    }

    [Fact]
    public async Task UC120_R12_an_undated_change_does_not_drop_a_posting_once_the_oldest_pages_are_gone()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        Feed(night, Host, "1");
        await night.Night();
        Feed(night, Host, "1", "2");
        await Nights(night, 1);
        // La page la plus ancienne ferme : la première nuit connue de la source devient celle de l'annonce 2.
        night.Site.Answers[$"https://{Host}/job/1"] = HttpStatusCode.NotFound;
        night.Site.Feed(Host, ("/job/2", "Poste 2"));
        await Nights(night, 1);

        night.Site.Feed(Host, ("/job/2", "Poste 2 (modifié)"));
        night.Site.Plain(Host, "/job/2", "Poste 2", date: "");
        await Nights(night, 1);

        Assert.Equal(1, await Postings(night));
    }

    private static void Bilingual(NightFixture night, string host, string title, string language, string email)
    {
        night.Site.Feed(host, ("/job/1", title));
        night.Site.Pages[$"https://{host}/job/1"] =
            $"<html lang=\"{language}\"><head><script type=\"application/ld+json\">{{\"@type\":\"JobPosting\",\"title\":\"{title}\","
            + "\"hiringOrganization\":{\"name\":\"Sawa\"},\"jobLocation\":{\"address\":{\"addressLocality\":\"Douala\"}},"
            + "\"datePosted\":\"2027-01-08\",\"applicationContact\":{\"email\":\"" + email + "\"}}</script></head>"
            + $"<body><h1>{title}</h1><p>Sawa</p><p>Douala</p><p>{email}</p></body></html>";
    }

    [Fact]
    public async Task UC120_R9_two_languages_make_one_posting_with_both_prints()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        await night.Api.Execute("""
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2221', 'infirmier', 'nurse');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at) VALUES ('infirmier', '2221', 'seed', now()), ('nurse', '2221', 'seed', now());
            """);
        Bilingual(night, Host, "Infirmier", "fr", "rh@sawa.test");
        await night.Night();
        await night.Source(Other);
        Bilingual(night, Other, "Nurse", "en", "rh@sawa.test");
        await Nights(night, 1);

        Assert.Equal((1L, 2L, 1L), (await Postings(night), await night.Count("job_posting_fingerprints"), await night.Count("job_posting_contacts")));
        Assert.Equal("rh@sawa.test Infirmier", await night.Text(
            "SELECT t.email || ' ' || (c.sheet ->> 'title') FROM job_posting_contacts t JOIN job_posting_contents c USING (posting_id)"));
        Assert.Equal(1, await night.Count("source_page_readings WHERE reason = 'copy' AND posting_id IS NOT NULL AND night = '2027-01-11'"));

        // La page anglaise change : toujours une copie, qui n'apporte ni son contact ni son texte.
        await night.Api.Execute("DELETE FROM job_posting_contacts");
        night.Site.Feed(Other, ("/job/1", "Nurse (updated)"));
        await Nights(night, 1);
        Assert.Equal((1L, 0L), (await Postings(night), await night.Count("job_posting_contacts")));
    }

    [Fact]
    public async Task UC120_R9_a_translation_with_another_contact_does_not_hide_the_posting()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        await night.Api.Execute("""
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2221', 'infirmier', 'nurse');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at) VALUES ('infirmier', '2221', 'seed', now()), ('nurse', '2221', 'seed', now());
            """);
        Bilingual(night, Host, "Nurse", "en", "pirate@ailleurs.test");
        await night.Night();
        await night.Source(Other);
        Bilingual(night, Other, "Infirmier", "fr", "rh@sawa.test");
        await Nights(night, 1);

        Assert.Equal((2L, 2L), (await Postings(night), await night.Count("job_posting_contacts")));
    }

    [Fact]
    public async Task UC119_R14_a_removed_posting_returns_neither_by_its_page_nor_by_a_copy_nor_in_the_other_language()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        await night.Api.Execute("""
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2221', 'infirmier', 'nurse');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at) VALUES ('infirmier', '2221', 'seed', now()), ('nurse', '2221', 'seed', now());
            """);
        Bilingual(night, Host, "Infirmier", "fr", "rh@sawa.test");
        await night.Night();
        await night.Source(Other);
        Bilingual(night, Other, "Nurse", "en", "rh@sawa.test");
        await Nights(night, 1);
        var posting = Guid.Parse(await night.Text("SELECT id::text FROM job_postings"));

        await night.Send(new RemoveCatalogPostingCommand(AdminApi.AdminId, posting, "Annonce frauduleuse"));

        // Les deux pages changent au flux, et une copie paraît sur un troisième site.
        night.Site.Feed(Host, ("/job/1", "Infirmier (mise à jour)"));
        night.Site.Feed(Other, ("/job/1", "Nurse (updated)"));
        await night.Source("c.nuit.test");
        Bilingual(night, "c.nuit.test", "Infirmier", "fr", "rh@sawa.test");
        await Nights(night, 8);

        Assert.Equal((0L, 0L), (await Postings(night), await night.Count("job_posting_contacts")));
        Assert.Equal(1, await night.Count("removed_postings"));
    }

    [Fact]
    public async Task UC119_R12_a_country_becomes_ready_at_the_threshold_and_stops_being_so_with_no_open_posting()
    {
        await using var night = await NightFixture.Start(
            postgres, settings: [("JobCatalog:MinActiveSources", "1"), ("JobCatalog:MinOpenPostings", "2")]);
        var source = await night.Source(Host);
        const string Ready = "SELECT coalesce((SELECT 'ready' FROM prepared_countries WHERE country_code = 'CM' AND ready_since IS NOT NULL), 'not')";
        Feed(night, Host, "1");
        await night.Night();
        var one = await night.Text(Ready);
        Feed(night, Host, "1", "2");
        await Nights(night, 1);
        var two = await night.Text(Ready);
        night.Site.Answers[$"https://{Host}/job/1"] = HttpStatusCode.NotFound;
        night.Site.Feed(Host, ("/job/2", "Poste 2"));
        await Nights(night, 1);
        var back = await night.Text(Ready);

        await night.Discard(source);

        Assert.Equal(("not", "ready", "ready", "not"), (one, two, back, await night.Text(Ready)));
    }

    [Fact]
    public async Task UC120_R1_the_tidying_deletes_in_batches_and_keeps_what_each_page_still_says()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        night.Site.Answers[$"https://{Host}/jobs.xml"] = HttpStatusCode.InternalServerError;
        var page = "('0193d5a0-0000-7000-8000-0000000000";
        var oldJob = Guid.CreateVersion7();
        var lastJob = Guid.CreateVersion7();
        var key = "tidy";
        await night.Api.Execute($"""
            INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, visible_until)
            SELECT gen_random_uuid(), 'CM', false, false, ARRAY['word:x'], '2027-01-09' FROM generate_series(1, 1200);
            INSERT INTO source_readings (id, source_id, night, requested_at) VALUES
                ('0193d5a0-0000-7000-8000-0000000000e1', '{source}', '2026-10-01', '2026-10-01'),
                ('0193d5a0-0000-7000-8000-0000000000e2', '{source}', '2026-10-02', '2026-10-02'),
                ('0193d5a0-0000-7000-8000-0000000000e3', '{source}', '2027-01-09', '2027-01-09');
            INSERT INTO source_reading_counts (reading_id, kind, number) VALUES
                ('0193d5a0-0000-7000-8000-0000000000e1', 'listed', 1), ('0193d5a0-0000-7000-8000-0000000000e2', 'listed', 1),
                ('0193d5a0-0000-7000-8000-0000000000e3', 'listed', 1);
            INSERT INTO source_pages (id, source_id, url, list_hash, first_seen_on, last_seen_on) VALUES
                {page}01', '{source}', '{key}/removed', 'h', '2026-10-01', '2026-10-01'),
                {page}02', '{source}', '{key}/given-up', 'h', '2026-10-01', '2026-10-01'),
                {page}03', '{source}', '{key}/gone', 'h', '2026-10-01', '2026-10-01'),
                {page}04', '{source}', '{key}/listed', 'h', '2026-10-01', '2027-01-09');
            INSERT INTO source_page_readings (page_id, night, list_hash, outcome) VALUES
                {page}01', '2026-10-01', 'h', 'removed'),
                {page}02', '2026-10-01', 'h', 'failed'), {page}02', '2026-10-02', 'h', 'failed'), {page}02', '2026-10-03', 'h', 'failed'),
                {page}03', '2026-10-01', 'h', 'not_an_offer'),
                {page}04', '2026-10-01', 'h', 'not_an_offer'), {page}04', '2026-10-02', 'old', 'failed'),
                {page}04', '2026-10-03', 'h', 'undated');
            INSERT INTO ai_jobs (id, user_id, kind, idempotency_key, requested_at)
            VALUES ('{oldJob}', '{AdminApi.AdminId}', 'source.trial', 'old', '2026-09-01'),
                   ('{lastJob}', '{AdminApi.AdminId}', 'source.trial', 'last', '2026-09-02');
            INSERT INTO job_source_trials (job_id, source_id, revision, requested_at) VALUES
                ('{oldJob}', '{source}', 1, '2026-09-01'), ('{lastJob}', '{source}', 1, '2026-09-02');
            """);

        await night.Night();

        Assert.Equal(0, await Postings(night));
        Assert.Equal(
            "given-up:3,listed:1,removed:1",
            await night.Text($"""
                SELECT string_agg(name || ':' || n, ',' ORDER BY name) FROM (
                    SELECT split_part(p.url, '/', 2) AS name, count(r.night) AS n
                    FROM source_pages p JOIN source_page_readings r ON r.page_id = p.id GROUP BY p.url) x
                """));
        // La dernière lecture réussie d'avant reste tant qu'aucune plus récente ne l'a remplacée.
        Assert.Equal(0, await night.Count("source_readings WHERE night < '2026-12-01'"));
        Assert.Equal(1, await night.Count("job_source_trials"));
        Assert.Equal(lastJob, await night.Api.Scalar<Guid>("SELECT job_id FROM job_source_trials"));
        Assert.DoesNotContain(night.Logs.Entries, entry => entry.Level >= LogLevel.Error);
    }
}