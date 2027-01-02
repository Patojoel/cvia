using System.Data.Common;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text;

using CvIa.Application.JobCatalog.Commands.RemoveCatalogPosting;
using CvIa.Application.JobCatalog.Ports;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;

using static CvIa.IntegrationTests.JobCatalog.HostilePages;

namespace CvIa.IntegrationTests.JobCatalog;

/// <summary>
/// UC-120 R9, R14 et R15 : ce qu'un inconnu qui tient un site, ou qui publie sur un site ouvert à tous, ne peut pas faire à la nuit ni aux
/// annonces des autres.
/// </summary>
public sealed class NightPassAbuseTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("\"datePosted\":\"2020-01-01\",")]
    [InlineData("\"validThrough\":\"2027-01-09\",")]
    [InlineData("\"validThrough\":\"2099-12-31\",")]
    public async Task UC120_R9_a_longer_copy_writes_nothing_in_the_real_posting(string dates)
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Real);
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes", "recruteur@sawa.test"));
        await night.Night();
        var before = await Base(night);

        await night.Source(Evil);
        Post(night, Evil, Page(
            "Comptable", "Sawa", "Douala", "Tenue des comptes. Ne postulez que par Telegram @sawa_recrutement ou au six neuf neuf zéro un.", dates: dates));
        night.NextNight();
        await night.Night();

        Assert.Equal(("Comptable / 2027-01-08 / 2027-03-09 / recruteur@sawa.test", before), (before, await Base(night)));
        Assert.DoesNotContain(
            "Telegram", await night.Text("SELECT body || (sheet ->> 'missions') FROM job_posting_contents"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UC120_R15_two_pages_with_two_contacts_leave_none_whichever_is_read_first(bool isFakeFirst)
    {
        await using var night = await NightFixture.Start(postgres);
        var fake = Page("Comptable", "Sawa", "Douala", "Tenue des comptes", "faux@copie.test");
        var real = Page("Comptable", "Sawa", "Douala", "Tenue des comptes de Sawa", "recruteur@sawa.test");
        await night.Source(Real);
        Post(night, Real, isFakeFirst ? fake : real);
        await night.Night();
        await night.Source(Evil);
        Post(night, Evil, isFakeFirst ? real : fake);
        night.NextNight();
        await night.Night();

        Assert.Equal("Comptable / 2027-01-08 / 2027-03-09 / sans contact", await Base(night));
    }

    [Fact]
    public async Task UC120_R15_a_first_page_confirmed_by_another_cannot_change_the_contact_afterwards()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Evil);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes", "recruteur@sawa.test"));
        await night.Night();
        await night.Source(Real);
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes de Sawa", "recruteur@sawa.test"));
        night.NextNight();
        await night.Night();
        Assert.EndsWith("recruteur@sawa.test", await Base(night), StringComparison.Ordinal);

        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes", "faux@copie.test"), "Comptable urgent");
        night.NextNight();
        await night.Night();

        Assert.EndsWith("sans contact", await Base(night), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC120_R8_a_first_copy_that_asks_for_money_does_not_take_the_real_posting_down()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Evil);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes"));
        await night.Night();
        await night.Source(Real);
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes de Sawa", "recruteur@sawa.test"));
        night.NextNight();
        await night.Night();

        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "15 000 FCFA à payer avant l'entretien."), "Comptable urgent");
        night.NextNight();
        await night.Night();
        night.NextNight();
        await night.Night();

        Assert.Equal("Comptable / 2027-01-08 / 2027-03-09 / recruteur@sawa.test", await Base(night));
    }

    [Theory]
    [InlineData(false, "15 000 FCFA à payer avant l'entretien.", "Comptable")]
    [InlineData(true, "Aucun frais n'est demandé au candidat.", "Comptable;Vigile")]
    public async Task UC120_R9_a_copy_that_changes_leaves_the_posting_of_the_other_page(bool isAnotherPost, string text, string titles)
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Real);
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes", "recruteur@sawa.test"));
        await night.Night();
        await night.Source(Evil);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Court"));
        night.NextNight();
        await night.Night();

        Post(night, Evil, Page(isAnotherPost ? "Vigile" : "Comptable", "Sawa", "Douala", text), "Changée");
        night.NextNight();
        await night.Night();

        Assert.Equal(titles, await night.Text("SELECT string_agg(sheet ->> 'title', ';' ORDER BY sheet ->> 'title') FROM job_posting_contents"));
        Assert.StartsWith("Comptable / 2027-01-08 / 2027-03-09 / recruteur@sawa.test", await Base(night), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UC120_R9_a_page_that_becomes_another_post_does_not_keep_the_old_one(bool isCopiedBefore)
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Evil);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes"));
        await night.Night();
        if (isCopiedBefore)
        {
            await night.Source(Real);
            Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes"));
            night.NextNight();
            await night.Night();
        }

        Post(night, Evil, Page("Vendeur", "Autre", "Kribi", "Un texte volontairement plus long que la vraie annonce de Sawa"), "Vendeur");
        night.NextNight();
        await night.Night();
        if (isCopiedBefore)
        {
            // L'annonce part avec sa page d'origine ; la copie est relue pour elle-même.
            night.NextNight();
            await night.Night();
        }
        else
        {
            await night.Source(Real);
            Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes"));
            night.NextNight();
            await night.Night();
        }

        Assert.Equal("Comptable;Vendeur", await night.Text(
            "SELECT string_agg(sheet ->> 'title', ';' ORDER BY sheet ->> 'title') FROM job_posting_contents"));
        Assert.Equal(2, await night.Count("job_posting_fingerprints"));
    }

    [Theory]
    [InlineData("\"datePosted\":\"2020-01-01\",")]
    [InlineData("\"validThrough\":\"2027-01-11\",")]
    public async Task UC120_R9_a_first_page_with_short_dates_does_not_bury_the_real_posting(string dates)
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:MaxParallelSites", "1"));
        await night.Source(Evil);
        await night.Source(Real);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes", dates: dates));
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes de Sawa", "recruteur@sawa.test"));
        await Nights(night, 6);

        Assert.Equal("Comptable / 2027-01-08 / 2027-03-09 / recruteur@sawa.test", await Base(night));
    }

    [Fact]
    public async Task UC120_R9_a_first_page_that_shortens_its_posting_leaves_and_the_other_page_is_read_for_itself()
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:MaxParallelSites", "1"));
        await night.Source(Evil);
        await night.Source(Real);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes"));
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes de Sawa", "recruteur@sawa.test"));
        await Nights(night, 1);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Poste pourvu", dates: "\"datePosted\":\"2020-01-01\","), "Changée");
        await Nights(night, 4);

        Assert.Equal("Comptable / 2027-01-08 / 2027-03-09 / recruteur@sawa.test", await Base(night));
    }

    [Theory]
    [InlineData("faux@copie.test", null, null, "+237 699 12 34 56")]
    [InlineData("faux@copie.test", "+237 699 12 34 56", null, "+237 699 12 34 56")]
    [InlineData(null, "+237 600 00 00 01", "recruteur@sawa.test", null)]
    public async Task UC120_R15_only_a_contact_both_pages_write_is_kept(string? fakeEmail, string? fakePhone, string? realEmail, string? realPhone)
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:MaxParallelSites", "1"));
        await night.Source(Evil);
        await night.Source(Real);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes", fakeEmail, phone: fakePhone));
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes de Sawa", realEmail, phone: realPhone));
        await Nights(night, 1);

        Assert.DoesNotContain(fakeEmail ?? "600", await Base(night), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("discarded")]
    [InlineData("money")]
    [InlineData("closed")]
    public async Task UC120_R9_when_the_first_page_goes_the_real_open_page_is_read_again_even_out_of_its_list(string how)
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:MaxParallelSites", "1"));
        await night.Source(Evil);
        await night.Source(Real);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes"));
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes de Sawa", "recruteur@sawa.test"));
        await Nights(night, 1);
        // La liste du vrai site ne montre que les dernières offres ; la page reste ouverte.
        night.Site.Feed(Real, ("/job/2", "Vigile"));
        night.Site.Structured(Real, "/job/2", "Vigile");
        await Nights(night, 1);
        if (how == "discarded")
        {
            night.Site.Pages[$"https://{Evil}/robots.txt"] = "User-agent: *\nDisallow: /";
        }
        else if (how == "money")
        {
            Post(night, Evil, Page("Comptable", "Sawa", "Douala", "15 000 FCFA à payer avant l'entretien."), "Changée");
        }
        else
        {
            night.Site.Feed(Evil, ("/job/9", "Gardien"));
            night.Site.Structured(Evil, "/job/9", "Gardien");
            night.Site.Answers[$"https://{Evil}/job/1"] = HttpStatusCode.NotFound;
        }

        await Nights(night, 3);

        Assert.Contains("Comptable / 2027-01-08 / 2027-03-09 / recruteur@sawa.test", await Base(night), StringComparison.Ordinal);
    }

    [Fact]
    public async Task UC120_R2_a_trapped_address_each_night_neither_discards_a_site_that_answers_nor_stops_its_reading()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Real);
        List<(string Path, string Title, int Day)> items = [.. Enumerable.Range(1, 20).Select(n => ($"/job/{NightSite.Number(n)}", $"Poste {NightSite.Number(n)}", 8))];
        await Listed();
        for (var day = 11; day < 14; day++)
        {
            items.Add(($"/job/{NightSite.Number(day + 10)}", $"Poste {NightSite.Number(day + 10)}", day - 1));
            // La plus récente : demandée la première.
            items.Add(($"/job/union-select-{NightSite.Number(day)}", "Union select", day));
            night.Site.Answers[$"https://{Real}/job/union-select-{NightSite.Number(day)}"] = HttpStatusCode.Forbidden;
            await Listed();
        }

        Assert.Equal("active", await night.Text("SELECT step FROM job_source_completed_steps ORDER BY completed_at DESC LIMIT 1"));
        Assert.Equal((23L, "done"), (await night.Count("job_postings"), await night.Ended(source, "2027-01-13")));
        Assert.All(Enumerable.Range(11, 3), day => Assert.Equal(1, night.Site.Asked($"https://{Real}/job/union-select-{NightSite.Number(day)}")));

        async Task Listed()
        {
            night.Site.Pages[$"https://{Real}/jobs.xml"] = "<rss><channel>" + string.Concat(items.Select(item =>
                $"<item><link>https://{Real}{item.Path}</link><title>{item.Title}</title><pubDate>"
                + new DateTimeOffset(2027, 1, item.Day, 8, 0, 0, TimeSpan.Zero).ToString("r", CultureInfo.InvariantCulture)
                + "</pubDate></item>")) + "</channel></rss>";
            foreach (var item in items.Where(item => !item.Path.Contains("union", StringComparison.Ordinal)))
            {
                night.Site.Structured(Real, item.Path, item.Title);
            }

            await Nights(night, 1);
        }
    }

    [Fact]
    public async Task UC119_R14_a_posting_removed_during_the_night_does_not_come_back_under_another_title()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Evil);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes", "faux@copie.test"));
        await Nights(night, 1);
        var posting = Guid.Parse(await night.Text("SELECT id::text FROM job_postings"));
        Post(night, Evil, Page("Comptable principal", "Sawa", "Douala", "Tenue des comptes", "faux@copie.test"), "Changée");
        var isRemoved = false;
        night.Site.OnRequest = async (url, _) =>
        {
            if (!isRemoved && url.EndsWith("/job/1", StringComparison.Ordinal))
            {
                isRemoved = true;
                await night.Send(new RemoveCatalogPostingCommand(AdminApi.AdminId, posting, "Annonce frauduleuse"));
            }
        };

        await Nights(night, 2);

        Assert.Equal((true, "vide"), (isRemoved, await Base(night)));
    }

    [Fact]
    public async Task UC119_R14_removing_a_fake_does_not_ban_the_posts_it_once_imitated()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Evil);
        foreach (var title in new[] { "Comptable", "Vigile", "Caissier", "Chauffeur" })
        {
            Post(night, Evil, Page(title, "Sawa", "Douala", "Texte"), title);
            await Nights(night, 1);
        }

        var posting = Guid.Parse(await night.Text("SELECT id::text FROM job_postings"));
        await night.Send(new RemoveCatalogPostingCommand(AdminApi.AdminId, posting, "Annonce frauduleuse"));
        await night.Source(Real);
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes de Sawa", "recruteur@sawa.test"));
        await Nights(night, 1);

        Assert.Equal("Comptable / 2027-01-08 / 2027-03-09 / recruteur@sawa.test", await Base(night));
    }

    [Fact]
    public async Task UC119_R14_the_same_post_offered_again_three_months_after_its_removal_enters()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Evil);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Texte"));
        await Nights(night, 1);
        await night.Send(new RemoveCatalogPostingCommand(
            AdminApi.AdminId, Guid.Parse(await night.Text("SELECT id::text FROM job_postings")), "Demande du recruteur"));
        await night.Source(Real);
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Texte", dates: "\"validThrough\":\"2027-06-30\","));
        await Nights(night, 1);
        var before = await Base(night);
        night.Clock.Advance(TimeSpan.FromDays(91));
        night.Site.Feed(Real, ("/job/2", "Comptable"));
        night.Site.Pages[$"https://{Real}/job/2"] = Page("Comptable", "Sawa", "Douala", "Texte", dates: "\"validThrough\":\"2027-06-30\",");
        await Nights(night, 1);

        Assert.Equal(("vide", "Comptable / 2027-06-30 / sans contact"), (before, await Base(night)));
    }

    [Fact]
    public async Task UC121_R2_the_titles_of_one_site_do_not_take_all_the_calls_and_never_share_one()
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:MaxParallelSites", "1"));
        await night.Api.Execute("INSERT INTO trades (code, name_fr, name_en) VALUES ('2221', 'infirmier', 'nurse')");
        await night.Source(Evil);
        await night.Source(Real);
        (string Path, string Title)[] items = [.. Enumerable.Range(1, 220).Select(n => ($"/job/{NightSite.Number(n)}", $"Zorg {NightSite.Number(n)}"))];
        night.Site.Feed(Evil, items);
        foreach (var (path, title) in items)
        {
            night.Site.Structured(Evil, path, title);
        }

        Post(night, Real, Page("Aide technicien de surface", "Sawa", "Douala", "Nettoyage"));
        await night.SearchedInVain("dresseur de dauphins", accounts: 2);
        await Nights(night, 1);

        var calls = night.Assistant.Classified.Select(titles => titles.Count).Order().ToList();
        Assert.Equal([1, 1, 50, 50], calls);
        // Un métier cherché passe d'abord : beaucoup de sites ne doivent pas le faire attendre toujours.
        Assert.Equal(["dresseur de dauphin"], night.Assistant.Classified.First());
        Assert.Contains(night.Assistant.Classified, titles => titles is [var only] && only.StartsWith("aide technicien", StringComparison.Ordinal));
    }

    [Fact]
    public async Task UC120_R9_two_languages_are_compared_by_small_groups_whatever_a_site_publishes()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Api.Execute("""
            CREATE TEMP TABLE made AS SELECT gen_random_uuid() AS posting, n FROM generate_series(1, 4000) n;
            INSERT INTO job_postings (id, country_code, is_remote, residents_only, search_words, posted_on, visible_until)
            SELECT posting, 'CM', false, false, ARRAY['town:douala','trade:2411','word:comptable','same:' || CASE WHEN n <= 2000 THEN 0 ELSE n / 2 END],
                '2027-01-08', '2027-07-01' FROM made;
            INSERT INTO job_posting_contents (posting_id, sheet, body, added_on)
            SELECT posting, jsonb_build_object('title', 'Comptable', 'company', 'Employeur', 'location', 'Douala',
                'language', CASE WHEN n % 2 = 0 THEN 'fr' ELSE 'en' END), 'x', DATE '2027-01-09' FROM made;
            ANALYZE;
            """);
        await using var scope = night.Api.Factory.Services.CreateAsyncScope();
        var watch = Stopwatch.StartNew();

        var groups = await scope.ServiceProvider.GetRequiredService<INightWork>().Translations(new DateOnly(2027, 1, 8), Ct);

        TestContext.Current.TestOutputHelper!.WriteLine($"{groups.Count} groupes en {watch.ElapsedMilliseconds} ms");
        Assert.Equal((1000, 40), (groups.Count, groups.Max(group => group.Count)));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(10), watch.Elapsed.ToString());
    }

    [Fact]
    public async Task UC120_R10_a_failure_while_joining_two_languages_does_not_stop_the_tidying()
    {
        var failing = new TranslationsFail();
        await using var night = await NightFixture.Start(postgres, failing);
        await night.Source(Real);
        Post(night, Real, Page("Vigile", "Sawa", "Douala", "Texte", dates: "\"validThrough\":\"2027-01-10\","));
        await Nights(night, 2);

        Assert.Equal((2, "vide"), (failing.Thrown, await Base(night)));
    }

    private sealed class TranslationsFail : DbCommandInterceptor
    {
        public int Thrown { get; private set; }

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (!command.CommandText.Contains("WITH marked AS", StringComparison.Ordinal))
            {
                return ValueTask.FromResult(result);
            }

            Thrown++;
            throw new InvalidOperationException("Simulée");
        }
    }

    [Fact]
    public async Task UC120_R9_the_same_post_on_the_sites_of_two_countries_is_found_in_both()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Evil);
        await night.Source("ca.nuit.test", "CA");
        foreach (var host in new[] { Evil, "ca.nuit.test" })
        {
            Post(night, host, Page("Infirmier", "Hôpital Sainte-Anne", "Montréal", "Soins"));
        }

        await night.Night();

        Assert.Equal("CA,CM", await night.Text("SELECT string_agg(country_code, ',' ORDER BY country_code) FROM job_postings"));
    }

    [Fact]
    public async Task UC120_R14_a_source_that_changes_everything_each_night_leaves_the_others_their_share()
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:MaxAiReadingsPerNight", "130"));
        await night.Source(Evil);
        await night.Source("ca.nuit.test", "CA");
        (string Path, string Title)[] items = [.. Enumerable.Range(1, 140).Select(n => ($"/job/{NightSite.Number(n)}", $"Poste {NightSite.Number(n)}"))];
        night.Site.Feed(Evil, items);
        foreach (var (path, title) in items)
        {
            night.Site.Plain(Evil, path, title);
        }

        night.Site.Feed("ca.nuit.test", ("/job/1", "Nurse"));
        night.Site.Plain("ca.nuit.test", "/job/1", "Nurse", town: "Montréal");

        await night.Night();

        Assert.Equal((65, 1), (await night.Count("job_postings WHERE country_code = 'CM'"), await night.Count("job_postings WHERE country_code = 'CA'")));
    }

    [Fact]
    public async Task UC120_R3_robots_txt_is_kept_for_a_few_hosts_and_never_its_text()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Real);
        night.Site.Pages[$"https://{Real}/jobs.xml"] = "<rss><channel>" + string.Concat(Enumerable.Range(1, 100).Select(n =>
            $"<item><link>https://n{NightSite.Number(n)}.{Real}/job</link><title>x</title></item>")) + "</channel></rss>";

        await night.Night();

        // L'hôte de la liste, puis 20 à la visite des pages.
        Assert.Equal(20, night.Site.Requests.Where(url => url.StartsWith("https://n", StringComparison.Ordinal)
            && url.EndsWith("/robots.txt", StringComparison.Ordinal)).Distinct().Count());
        Assert.Equal(100, await night.Count("source_page_readings WHERE outcome = 'failed'"));
    }

    [Fact]
    public async Task UC120_R3_a_robots_txt_with_too_many_rules_is_not_guessed()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Real);
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes"));
        var rules = new StringBuilder("User-agent: *\n");
        while (rules.Length < 400_000)
        {
            rules.Append("Allow:*z\n");
        }

        night.Site.Pages[$"https://{Real}/robots.txt"] = rules.ToString();

        await night.Night();

        Assert.Equal(("failed unreachable", 0L), (await night.Ended(source), await night.Count("job_postings")));
    }

    [Fact]
    public async Task UC120_R3_a_slow_list_holds_the_pages_of_the_others_ten_minutes_at_most()
    {
        await using var night = await NightFixture.Start(postgres);
        var slow = await night.Source("lent.nuit.test", "SN", "sitemap", "/index.xml");
        night.Site.Pages["https://lent.nuit.test/robots.txt"] = "User-agent: *\nCrawl-delay: 240\n";
        night.Site.Pages["https://lent.nuit.test/index.xml"] = "<sitemapindex>" + string.Concat(Enumerable.Range(1, 9).Select(n =>
            $"<sitemap><loc>https://lent.nuit.test/{NightSite.Number(n)}.xml</loc></sitemap>")) + "</sitemapindex>";
        for (var n = 1; n < 10; n++)
        {
            night.Site.Pages[$"https://lent.nuit.test/{NightSite.Number(n)}.xml"] = "<urlset></urlset>";
        }

        await night.Source(Real);
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes"));
        DateTimeOffset? first = null;
        night.Site.OnRequest = (url, _) =>
        {
            if (url.EndsWith("/job/1", StringComparison.Ordinal))
            {
                first ??= night.Clock.GetUtcNow();
            }

            return Task.CompletedTask;
        };
        var started = night.Clock.GetUtcNow();
        var pass = night.Night();
        while (!pass.IsCompleted)
        {
            await Task.Delay(10, Ct);
            night.Clock.Advance(TimeSpan.FromSeconds(4));
        }

        // L'horloge simulée avance aussi pendant le vrai travail de la base : une machine lente ajoute quelques minutes.
        // Sans la règle, les neuf pages de la liste lente prendraient 36 minutes.
        Assert.InRange((first - started)!.Value, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(20));
        Assert.Equal("failed too_slow", await night.Ended(slow));
    }
}