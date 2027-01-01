using System.Net;

using CvIa.Api.Shared.Operator;
using CvIa.Domain.Ai.Errors;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.Logging;

namespace CvIa.IntegrationTests.JobCatalog;

/// <summary>UC-120 : les règles du passage de nuit, sur PostgreSQL réel et des sites simulés. Aucun vrai site n'est joint.</summary>
public sealed class NightPassRulesTests(PostgresFixture postgres)
{
    private const string Host = "a.nuit.test";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static (string, string)[] Items(int from, int count) =>
        [.. Enumerable.Range(from, count).Select(n => ($"/job/{NightSite.Number(n)}", $"Poste {NightSite.Number(n)}"))];

    private static void Plain(NightFixture night, string host, (string Path, string Title)[] items)
    {
        night.Site.Feed(host, items);
        foreach (var (path, title) in items)
        {
            night.Site.Plain(host, path, title);
        }
    }

    [Fact]
    public async Task UC120_R4_only_the_new_and_modified_postings_are_read_by_the_ai()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Plain(night, Host, Items(1, 40));
        await night.Night();
        var first = night.Assistant.Reads.Count;

        night.NextNight();
        await night.Night();
        var unchanged = night.Assistant.Reads.Count - first;

        night.NextNight();
        Plain(night, Host, Items(1, 46));
        night.Site.Feed(Host, [("/job/1", "Poste 1 modifié"), .. Items(2, 45)]);
        night.Site.Plain(Host, "/job/1", "Poste 1", "Deux postes");
        await night.Night();

        Assert.Equal((40, 0, 7), (first, unchanged, night.Assistant.Reads.Count - first));
        Assert.Equal((6, 1), (await night.Number(source, "added", "2027-01-12"), await night.Number(source, "updated", "2027-01-12")));
        // L'annonce modifiée reste une seule annonce, avec ses deux empreintes si son poste change, sinon une.
        Assert.Equal(46, await night.Count("job_postings"));
    }

    [Fact]
    public async Task UC120_R4_a_page_with_its_job_block_costs_no_ai_and_is_searchable()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        night.Site.Feed(Host, ("/job/1", "Comptable"));
        night.Site.Structured(Host, "/job/1", "Comptable senior", extra: "Tenir les comptes");
        await night.Api.Execute("""
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2411', 'comptable', 'accountant');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at) VALUES ('comptable', '2411', 'seed', now());
            """);

        await night.Night();

        Assert.Empty(night.Assistant.Reads);
        Assert.Equal(
            "CM false 2027-01-08 2027-03-09 town:douala,trade:2411,word:comptable",
            await night.Text("""
                SELECT concat_ws(' ', country_code, is_remote::text, posted_on, visible_until,
                    (SELECT string_agg(w, ',' ORDER BY w) FROM unnest(search_words) w WHERE w NOT LIKE 'same:%' AND w NOT LIKE 'copy:%')) FROM job_postings
                """));
        Assert.Contains("Tenir les comptes", await night.Text("SELECT sheet ->> 'missions' FROM job_posting_contents"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC120_R14_beyond_the_cap_of_the_night_the_postings_wait()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Plain(night, Host, Items(1, 320));

        await night.Night();

        Assert.Equal((300, 300, 20), (night.Assistant.Reads.Count, await night.Count("job_postings"), await night.Number(source, "waiting")));
        Assert.Equal("done", await night.Ended(source));
    }

    [Fact]
    public async Task UC120_R1_Cameroon_is_read_before_Canada()
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:MaxAiReadingsPerNight", "1"));
        var canada = await night.Source("ca.nuit.test", "CA");
        var cameroon = await night.Source("cm.nuit.test");
        Plain(night, "ca.nuit.test", [("/job/1", "Nurse")]);
        Plain(night, "cm.nuit.test", [("/job/1", "Infirmier")]);

        await night.Night();

        Assert.Equal(["Infirmier"], night.Assistant.Reads);
        Assert.Equal((0, 1), (await night.Number(cameroon, "waiting"), await night.Number(canada, "waiting")));
    }

    [Fact]
    public async Task UC120_R14_three_failures_in_a_row_stop_the_ai_and_the_free_pages_still_enter()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Plain(night, Host, Items(1, 6));
        night.Site.Feed(Host, [.. Items(1, 6), ("/job/libre", "Gardien")]);
        night.Site.Structured(Host, "/job/libre", "Gardien");
        night.Assistant.OnRead = (_, _) => throw new AiUnavailable();

        await night.Night();

        Assert.Equal((3, 1, 6), (night.Assistant.Reads.Count, await night.Count("job_postings"), await night.Number(source, "waiting")));
        Assert.Equal(3, await night.Count("ai_calls"));
    }

    [Fact]
    public async Task UC120_R6_an_invalid_answer_is_asked_twice_then_waits_and_is_left_aside_after_three_nights()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Plain(night, Host, Items(1, 1));
        night.Assistant.OnRead = (_, _) => throw new AiOutputRejected();

        await night.Night();
        var first = night.Assistant.Reads.Count;
        await night.Night();
        var sameNight = night.Assistant.Reads.Count;
        night.NextNight();
        await night.Night();
        night.NextNight();
        await night.Night();
        night.NextNight();
        await night.Night();

        Assert.Equal((2, 2, 6), (first, sameNight, night.Assistant.Reads.Count));
        Assert.Equal((1, 1), (await night.Number(source, "failed", "2027-01-12"), await night.Number(source, "given_up", "2027-01-12")));
    }

    [Fact]
    public async Task UC120_R3_between_two_pages_of_a_site_the_night_waits_what_the_site_asks()
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:DefaultDelaySeconds", "5"));
        await night.Source(Host);
        night.Site.Pages[$"https://{Host}/robots.txt"] = "User-agent: *\nCrawl-delay: 10\n";
        night.Site.Feed(Host, Items(1, 3));
        foreach (var (path, title) in Items(1, 3))
        {
            night.Site.Structured(Host, path, title);
        }

        var asked = new List<DateTimeOffset>();
        night.Site.OnRequest = (url, _) =>
        {
            if (url.Contains("/job/", StringComparison.Ordinal))
            {
                asked.Add(night.Clock.GetUtcNow());
            }

            return Task.CompletedTask;
        };

        var pass = night.Night();
        while (!pass.IsCompleted)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), Ct);
            night.Clock.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.Equal(("done", 3), (await pass, asked.Count));
        Assert.All(asked.Zip(asked.Skip(1)), pair => Assert.True(pair.Second - pair.First >= TimeSpan.FromSeconds(10)));
    }

    [Theory]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(451)]
    public async Task UC120_R2_a_refused_page_stops_the_night_at_once_and_a_second_night_without_any_page_discards_the_source(int refusal)
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Plain(night, Host, Items(1, 3));
        foreach (var (path, _) in Items(1, 3))
        {
            night.Site.Answers[$"https://{Host}{path}"] = (HttpStatusCode)refusal;
        }

        await night.Night();

        Assert.Equal(("cut blocked", 1), (await night.Ended(source), Pages(night)));
        Assert.Equal("active", await Step(night));

        night.NextNight();
        await night.Night();

        Assert.Equal(("refused blocked", 2), (await night.Ended(source, "2027-01-11"), Pages(night)));
        Assert.Equal("discarded Le site refuse les robots.", await Step(night));
        // La page déjà refusée n'est pas redemandée.
        Assert.Equal(2, night.Site.Requests.Where(url => url.Contains("/job/", StringComparison.Ordinal)).Distinct().Count());
        Assert.Empty(night.Assistant.Reads);
        Assert.Equal(0, await night.Count("admin_audit_entries WHERE action LIKE 'job_source%'"));
    }

    [Theory]
    [InlineData("robots", "robots_forbidden")]
    [InlineData("list", "blocked")]
    public async Task UC120_R2_a_refused_list_or_robots_txt_discards_the_source_at_once(string refusal, string reason)
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Plain(night, Host, Items(1, 3));
        if (refusal == "robots")
        {
            night.Site.Pages[$"https://{Host}/robots.txt"] = "User-agent: *\nDisallow: /job/\n";
        }
        else
        {
            night.Site.Answers[$"https://{Host}/jobs.xml"] = HttpStatusCode.Forbidden;
        }

        await night.Night();

        Assert.Equal(($"refused {reason}", 0), (await night.Ended(source), Pages(night)));
        Assert.Equal("discarded Le site refuse les robots.", await Step(night));
    }

    [Fact]
    public async Task UC120_R2_one_page_refused_for_its_address_does_not_discard_its_site()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        night.Site.Feed(Host, ("/job/1", "Comptable"), ("/job/2", "Vendeur"), ("/job/select-union", "Gardien"));
        night.Site.Structured(Host, "/job/1", "Comptable");
        night.Site.Structured(Host, "/job/2", "Vendeur");
        night.Site.Answers[$"https://{Host}/job/select-union"] = HttpStatusCode.Forbidden;

        await night.Night();
        night.NextNight();
        await night.Night();

        Assert.Equal(("done", 2), (await night.Ended(source, "2027-01-11"), await night.Count("job_postings")));
        Assert.Equal("active", await Step(night));
        Assert.Equal(1, night.Site.Asked($"https://{Host}/job/select-union"));
    }

    private static int Pages(NightFixture night) => night.Site.Requests.Count(url => url.Contains("/job/", StringComparison.Ordinal));

    private static Task<string> Step(NightFixture night) =>
        night.Text("SELECT concat_ws(' ', step, reason) FROM job_source_states ORDER BY requested_at DESC LIMIT 1");

    [Fact]
    public async Task UC120_R2_a_few_pages_forbidden_by_robots_are_left_aside_and_the_source_stays()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Plain(night, Host, Items(1, 3));
        night.Site.Pages[$"https://{Host}/robots.txt"] = "User-agent: *\nDisallow: /job/2\n";

        await night.Night();

        Assert.Equal(("done", 2), (await night.Ended(source), await night.Count("job_postings")));
        Assert.DoesNotContain(night.Site.Requests, url => url.EndsWith("/job/2", StringComparison.Ordinal));
        Assert.Equal("active", await night.Text("SELECT step FROM job_source_states ORDER BY requested_at DESC LIMIT 1"));
    }

    [Fact]
    public async Task UC120_R2_a_source_stopped_in_the_middle_of_the_night_is_not_read_any_further()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        Plain(night, Host, Items(1, 4));
        night.Assistant.OnRead = (_, _) => night.Stop(source);

        await night.Night();

        Assert.Equal(1, night.Site.Requests.Count(url => url.Contains("/job/", StringComparison.Ordinal)));
        Assert.Equal(("cut source_stopped", 3), (await night.Ended(source), await night.Number(source, "waiting")));
    }

    [Fact]
    public async Task A_trapped_page_never_stops_its_source_and_a_broken_source_never_stops_the_night()
    {
        await using var night = await NightFixture.Start(postgres);
        var broken = await night.Source("panne.nuit.test");
        var source = await night.Source(Host);
        Plain(night, Host, Items(1, 3));
        night.Site.OnRequest = (url, _) => url.EndsWith("/job/2", StringComparison.Ordinal) || url == "https://panne.nuit.test/jobs.xml"
            ? throw new InvalidOperationException("secret@sawa.cm")
            : Task.CompletedTask;

        var status = await night.Night();

        Assert.Equal(("done", "failed error", "done"), (status, await night.Ended(broken), await night.Ended(source)));
        Assert.Equal((2, 1), (await night.Count("job_postings"), await night.Number(source, "failed")));
        Assert.NotEmpty(night.Logs.Entries);
        Assert.DoesNotContain("secret@sawa.cm", night.Logs.Everything, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC120_R8_a_posting_that_asks_for_money_does_not_enter_or_leaves_the_base()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        night.Site.Feed(Host, ("/job/1", "Caissière"), ("/job/2", "Vendeur"));
        night.Site.Plain(Host, "/job/1", "Caissière", "Envoyez 15 000 FCFA de frais de dossier.");
        night.Site.Plain(Host, "/job/2", "Vendeur", "Aucun frais n'est demandé au candidat.");

        await night.Night();

        Assert.Equal((1, 1), (await night.Count("job_postings"), await night.Number(source, "money")));

        night.NextNight();
        night.Site.Feed(Host, ("/job/1", "Caissière"), ("/job/2", "Vendeur urgent"));
        night.Site.Plain(Host, "/job/2", "Vendeur", "15 000 FCFA à payer avant l'entretien.");
        await night.Night();

        Assert.Equal((0, 0), (await night.Count("job_postings"), await night.Count("job_posting_contents")));
    }

    [Fact]
    public async Task UC120_R9_the_same_post_on_three_sites_is_one_and_two_towns_are_two()
    {
        await using var night = await NightFixture.Start(postgres);
        var sources = new List<Guid>();
        foreach (var (host, town, extra) in new[] { ("a.nuit.test", "Douala", "Court"), ("b.nuit.test", "Douala", "Un texte bien plus complet que les deux autres sites"), ("c.nuit.test", "Douala", ""), ("d.nuit.test", "Yaoundé", "") })
        {
            sources.Add(await night.Source(host));
            night.Site.Feed(host, ("/job/1", "Comptable"));
            night.Site.Structured(host, "/job/1", "Comptable", town, extra);
        }

        await night.Night();

        Assert.Equal((2, 4, 2), (await night.Count("job_postings"), await night.Count("source_page_readings WHERE outcome = 'kept'"),
            await night.Count("job_posting_fingerprints")));
        var duplicates = 0;
        foreach (var source in sources)
        {
            duplicates += await night.Number(source, "duplicate");
        }

        Assert.Equal(2, duplicates);
    }

    [Fact]
    public async Task UC120_R12_an_undated_posting_already_there_is_set_aside_without_ai_and_a_later_one_is_kept()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        night.Site.Feed(Host, ("/job/1", "Gardien"));
        night.Site.Plain(Host, "/job/1", "Gardien", date: "Urgent");

        await night.Night();

        Assert.Equal((0, 0, 1), (night.Assistant.Reads.Count, await night.Count("job_postings"),
            await night.Count("source_page_readings WHERE outcome = 'undated'")));

        night.NextNight();
        night.Site.Feed(Host, ("/job/1", "Gardien"), ("/job/2", "Maçon"));
        night.Site.Plain(Host, "/job/2", "Maçon", date: "Urgent");
        await night.Night();

        Assert.Equal("2027-02-10 sans date", await night.Text("SELECT concat_ws(' ', visible_until, coalesce(posted_on::text, 'sans date')) FROM job_postings"));
    }

    [Fact]
    public async Task UC120_R15_the_contact_is_kept_apart_and_never_logged()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        night.Site.Feed(Host, ("/job/1", "Comptable"));
        night.Site.Pages[$"https://{Host}/job/1"] = """
            <html><body><h1>Comptable</h1><p>Offre d'emploi</p><p>Entreprise : Sawa</p><p>Lieu : Douala</p><p>Publié il y a 2 jours</p>
            <p>Courriel : recruteur@sawa.cm</p><p>Téléphone : +237 699 00 11 22</p></body></html>
            """;

        await night.Night();

        Assert.Equal("recruteur@sawa.cm +237699001122", await night.Text("SELECT concat_ws(' ', email, phone) FROM job_posting_contacts"));
        var elsewhere = await night.Text("""
            SELECT concat((SELECT string_agg(t::text, '') FROM job_posting_contents t),
                (SELECT string_agg(p::text, '') FROM job_postings p), (SELECT string_agg(r::text, '') FROM source_page_readings r))
            """);
        Assert.NotEmpty(night.Logs.Entries);
        foreach (var secret in new[] { "recruteur@", "699 00 11 22", "699001122" })
        {
            Assert.DoesNotContain(secret, elsewhere, StringComparison.Ordinal);
            Assert.DoesNotContain(secret, night.Logs.Everything, StringComparison.Ordinal);
        }

        // Le journal ne porte aucune adresse de page.
        Assert.DoesNotContain(night.Logs.Entries, entry => entry.Level >= LogLevel.Information && entry.Text.Contains("/job/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task UC119_R14_a_removed_posting_does_not_come_back()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        night.Site.Feed(Host, ("/job/1", "Comptable"));
        night.Site.Structured(Host, "/job/1", "Comptable");
        await night.Night();
        await night.Api.Execute("""
            INSERT INTO removed_postings (fingerprint, removed_at) SELECT fingerprint, now() FROM job_posting_fingerprints;
            DELETE FROM job_postings;
            """);
        await night.Source("b.nuit.test");
        night.Site.Feed("b.nuit.test", ("/job/1", "Comptable"));
        night.Site.Structured("b.nuit.test", "/job/1", "Comptable");

        night.NextNight();
        await night.Night();

        Assert.Equal((0, 1), (await night.Count("job_postings"), await night.Count("source_page_readings WHERE outcome = 'removed'")));
    }

    [Fact]
    public async Task UC120_R13_a_list_that_gave_postings_and_gives_none_is_a_failure_that_removes_nothing()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Host);
        night.Site.Feed(Host, ("/job/1", "Comptable"));
        night.Site.Structured(Host, "/job/1", "Comptable");
        await night.Night();

        night.NextNight();
        night.Site.Feed(Host);
        await night.Night();

        Assert.Equal(("failed empty", 1L), (await night.Ended(source, "2027-01-11"), await night.Count("job_postings")));
    }

    [Fact]
    public async Task UC121_R2_an_unknown_title_is_classified_once_and_learnt()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Host);
        night.Site.Feed(Host, ("/job/1", "Grutier portuaire"));
        night.Site.Structured(Host, "/job/1", "Grutier portuaire");
        await night.Api.Execute("INSERT INTO trades (code, name_fr, name_en) VALUES ('8343', 'grutier', 'crane operator')");
        night.Assistant.Code = "8343";

        await night.Night();
        night.NextNight();
        await night.Night();

        Assert.Equal(["grutier portuaire"], Assert.Single(night.Assistant.Classified));
        Assert.Equal("grutier portuaire 8343 ai", await night.Text("SELECT concat_ws(' ', name_key, trade_code, origin) FROM trade_names"));
        Assert.Equal(1, await night.Count("job_postings WHERE search_words @> ARRAY['trade:8343']"));
    }

    [Fact]
    public async Task The_operator_runs_the_night_by_hand_and_without_a_contact_no_site_is_read()
    {
        await using var night = await NightFixture.Start(postgres);
        await using var off = await NightFixture.Start(postgres, settings: ("JobCatalog:Contact", ""));
        using var output = new StringWriter();
        using var refused = new StringWriter();

        var done = await OperatorCommands.Run(night.Api.Factory.Services, ["catalog", "night", "--now"], output, Ct);
        var closed = await OperatorCommands.Run(off.Api.Factory.Services, ["catalog", "night", "--now"], refused, Ct);

        Assert.Equal((0, "night done", 1, "night reading_off"), (done, output.ToString().Trim(), closed, refused.ToString().Trim()));
    }

    [Fact]
    public async Task UC121_R2_a_trade_searched_in_vain_is_learnt_by_the_next_night_if_it_is_made_of_letters()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Api.Execute($"""
            INSERT INTO trades (code, name_fr, name_en) VALUES ('2411', 'Comptable', 'Accountant');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at) VALUES ('comptable', '2411', 'seed', now());
            """);
        foreach (var job in new[] { "dresseur de dauphins", "comptable", "agent 007" })
        {
            await night.SearchedInVain(job, accounts: 2);
        }

        await night.SearchedInVain("vieux metier", accounts: 2);
        await night.Api.Execute("UPDATE empty_searches SET searched_on = '2027-01-05' WHERE job = 'vieux metier'");
        // Un seul compte : ce nom vaudrait pour tous, et c'est peut-être celui d'une personne.
        await night.SearchedInVain("awa ngono", accounts: 1);
        night.Assistant.Code = "2411";

        await night.Night();

        Assert.Equal(["dresseur de dauphin"], Assert.Single(night.Assistant.Classified));
        Assert.Equal("ai", await night.Text("SELECT origin FROM trade_names WHERE name_key = 'dresseur de dauphin'"));
    }

    [Fact]
    public async Task UC121_R12_the_night_forgets_what_was_obtained_or_searched_in_vain_more_than_60_days_ago()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Api.Execute($"""
            INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, visible_until)
            VALUES ('0193d5a0-0000-7000-8000-000000000001', 'CM', false, false, ARRAY['word:x'], '2027-03-01');
            INSERT INTO job_posting_fingerprints (fingerprint, posting_id) VALUES ('encore-la', '0193d5a0-0000-7000-8000-000000000001');
            INSERT INTO obtained_postings (user_id, fingerprint, obtained_at) VALUES
                ('{AdminApi.AdminId}', 'encore-la', '2026-10-01'), ('{AdminApi.AdminId}', 'partie', '2026-10-01'),
                ('{AdminApi.AdminId}', 'recente', '2026-12-30');
            INSERT INTO empty_searches (id, user_id, country_code, job, town, searched_on) VALUES
                (gen_random_uuid(), '{AdminApi.AdminId}', 'CM', 'vieux', '', '2026-11-01'),
                (gen_random_uuid(), '{AdminApi.AdminId}', 'CM', 'recent', '', '2026-12-30');
            """);
        // Une page porte l'annonce, sinon le ménage l'efface avant.
        var source = await night.Source(Host);
        await night.Api.Execute($"""
            INSERT INTO source_pages (id, source_id, url, list_hash, first_seen_on, last_seen_on)
            VALUES ('0193d5a0-0000-7000-8000-000000000002', '{source}', 'https://{Host}/job/9', 'h', '2027-01-09', '2027-01-09');
            INSERT INTO source_page_readings (page_id, night, list_hash, outcome, posting_id)
            VALUES ('0193d5a0-0000-7000-8000-000000000002', '2027-01-09', 'h', 'kept', '0193d5a0-0000-7000-8000-000000000001');
            """);
        night.Site.Feed(Host, ("/job/9", "Poste 9"));
        night.Site.Plain(Host, "/job/9", "Poste 9");

        await night.Night();

        Assert.Equal(2, await night.Count("obtained_postings"));
        Assert.Equal(0, await night.Count("obtained_postings WHERE fingerprint = 'partie'"));
        Assert.Equal("recent", await night.Text("SELECT string_agg(job, ',') FROM empty_searches"));
    }
}