using System.Globalization;
using System.Net;

using CvIa.Application.JobCatalog.Night;
using CvIa.Application.JobCatalog.Ports;
using CvIa.Application.JobSearches.Commands.CountJobSearch;
using CvIa.Application.JobSearches.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.IntegrationTests.Infrastructure;

using Microsoft.Extensions.DependencyInjection;

using static CvIa.IntegrationTests.JobCatalog.HostilePages;

namespace CvIa.IntegrationTests.JobCatalog;

/// <summary>
/// UC-119 à UC-121 : ce qu'une page, une copie ou une recherche gratuite ne peut pas faire perdre aux autres. Chaque test rejoue une attaque
/// du troisième contrôle de sécurité.
/// </summary>
public sealed class NightPassLossTests(PostgresFixture postgres)
{
    // Un inconnu publie dix annonces à l'adresse piégée sur un site ouvert à tous, deux jours de suite.
    [Theory]
    [InlineData(9)]
    [InlineData(10)]
    public async Task UC120_R2_ten_trapped_addresses_two_nights_running_do_not_discard_a_site_that_answers(int traps)
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Real);
        List<(string Path, string Title, int Day)> items = [.. Enumerable.Range(1, 20).Select(n => ($"/job/{NightSite.Number(n)}", $"Poste {NightSite.Number(n)}", 8))];
        await Listed();
        for (var day = 11; day < 14; day++)
        {
            items.Add(($"/job/{NightSite.Number(day + 10)}", $"Poste {NightSite.Number(day + 10)}", day - 1));
            for (var trap = 0; trap < traps; trap++)
            {
                var path = $"/job/union-select-{NightSite.Number(day)}-{NightSite.Number(trap)}";
                items.Add((path, "Union select", day));
                night.Site.Answers[$"https://{Real}{path}"] = HttpStatusCode.Forbidden;
            }

            await Listed();
        }

        TestContext.Current.TestOutputHelper!.WriteLine(await night.Text("""
            SELECT string_agg(r.night || ' ' || s.outcome || ' ' || coalesce(s.reason, '-'), ' ; ' ORDER BY r.night)
            FROM source_readings r JOIN source_reading_completed_steps s ON s.reading_id = r.id
            """));
        Assert.Equal(
            ("active", true),
            (await night.Text("SELECT step FROM job_source_completed_steps ORDER BY completed_at DESC LIMIT 1"), await night.Count("job_postings") >= 20));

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

    // La vraie page a été une copie, puis a changé de titre : elle a sa propre annonce. Celle du site hostile s'en va.
    [Theory]
    [InlineData("closed")]
    [InlineData("money")]
    [InlineData("expired")]
    [InlineData("discarded")]
    public async Task UC120_R9_a_posting_that_leaves_does_not_take_the_new_posting_of_a_page_that_once_copied_it(string how)
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:MaxParallelSites", "1"));
        var evil = await night.Source(Evil);
        await night.Source(Real);
        var dates = how == "expired" ? "\"validThrough\":\"2027-01-11\"," : Fresh;
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes", dates: dates));
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes de Sawa", "recruteur@sawa.test"));
        await Nights(night, 1);
        Post(night, Real, Page("Comptable bilingue", "Sawa", "Douala", "Tenue des comptes de Sawa", "recruteur@sawa.test"), "Comptable bilingue");
        await Nights(night, 1);
        Assert.Contains("Comptable bilingue / 2027-01-08 / 2027-03-09 / recruteur@sawa.test", await Base(night), StringComparison.Ordinal);

        if (how == "closed")
        {
            night.Site.Feed(Evil, ("/job/9", "Gardien"));
            night.Site.Structured(Evil, "/job/9", "Gardien");
            night.Site.Answers[$"https://{Evil}/job/1"] = HttpStatusCode.NotFound;
        }
        else if (how == "money")
        {
            Post(night, Evil, Page("Comptable", "Sawa", "Douala", "15 000 FCFA à payer avant l'entretien."), "Changée");
        }
        else if (how == "discarded")
        {
            await night.Discard(evil);
        }

        await Nights(night, 1);

        Assert.Contains("Comptable bilingue / 2027-01-08 / 2027-03-09 / recruteur@sawa.test", await Base(night), StringComparison.Ordinal);
    }

    // Suite de l'attaque : la vraie annonce partie, une copie qui attendait prend sa place, avec son texte.
    [Fact]
    public async Task UC120_R9_the_real_posting_is_not_replaced_by_the_text_of_a_hostile_site()
    {
        await using var night = await NightFixture.Start(postgres, settings: ("JobCatalog:MaxParallelSites", "1"));
        await night.Source(Evil);
        await night.Source(Real);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes"));
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes de Sawa"));
        await Nights(night, 1);
        Post(night, Real, Page("Comptable bilingue", "Sawa", "Douala", "Tenue des comptes de Sawa"), "Comptable bilingue");
        await Nights(night, 1);

        Post(night, Evil, Page("Comptable bilingue", "Sawa", "Douala", "Ne postulez que par notre page Sawa Emploi", "faux@copie.test"), "Comptable bilingue", "/job/2");
        night.Site.Answers[$"https://{Evil}/job/1"] = HttpStatusCode.NotFound;
        await Nights(night, 2);

        TestContext.Current.TestOutputHelper!.WriteLine(await Base(night));
        Assert.Contains("Tenue des comptes de Sawa", await night.Text(
            "SELECT string_agg(body, ' ; ') FROM job_posting_contents WHERE sheet ->> 'title' = 'Comptable bilingue'"), StringComparison.Ordinal);
    }

    // Le recruteur avance sa date limite ; il suffit d'une copie ailleurs pour que l'annonce reste ouverte et payante.
    [Fact]
    public async Task UC120_R10_a_copy_does_not_hold_a_posting_its_own_page_ends_sooner()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Real);
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes", "recruteur@sawa.test", "\"validThrough\":\"2027-06-30\","));
        await Nights(night, 1);
        await night.Source(Evil);
        Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes", "recruteur@sawa.test", "\"validThrough\":\"2027-06-30\","));
        await Nights(night, 1);
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes", "recruteur@sawa.test", "\"validThrough\":\"2027-01-13\","), "Changée");
        await Nights(night, 1);

        Assert.Equal("Comptable / 2027-01-13 / recruteur@sawa.test", await Base(night));
    }

    // R12 : l'annonce modifiée garde l'empreinte de qui l'a déjà obtenue. Une copie hostile l'en empêche.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UC121_R12_a_copy_does_not_make_a_candidate_pay_again_for_a_posting_whose_title_changes(bool isCopied)
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Source(Real);
        Post(night, Real, Page("Comptable", "Sawa", "Douala", "Tenue des comptes"));
        await Nights(night, 1);
        await Ready(night);
        await night.Api.Execute($"""
            INSERT INTO obtained_postings (user_id, fingerprint, obtained_at)
            SELECT '{AdminApi.AdminId}', fingerprint, now() FROM job_posting_fingerprints
            """);
        if (isCopied)
        {
            await night.Source(Evil);
            Post(night, Evil, Page("Comptable", "Sawa", "Douala", "Tenue des comptes"));
            await Nights(night, 1);
        }

        Post(night, Real, Page("Comptable bilingue", "Sawa", "Douala", "Tenue des comptes"), "Comptable bilingue");
        await Nights(night, 1);

        Assert.Equal(0, (await Count(night, "Comptable bilingue")).Offers);
    }

    // La page redemandée après un refus est tirée au hasard : si elle est piégée, sa panne n'est rattrapée nulle part.
    [Fact]
    public async Task UC120_R2_a_known_page_that_breaks_the_reader_does_not_stop_the_site()
    {
        await using var night = await NightFixture.Start(postgres);
        var source = await night.Source(Real);
        night.Site.Feed(Real, ("/job/1", "Vigile"));
        night.Site.Structured(Real, "/job/1", "Vigile");
        await Nights(night, 1);
        night.Site.Feed(Real, ("/job/1", "Vigile"), ("/job/2", "Comptable"), ("/job/select", "Union select"));
        night.Site.Structured(Real, "/job/2", "Comptable");
        night.Site.Answers[$"https://{Real}/job/select"] = HttpStatusCode.Forbidden;
        night.Site.OnRequest = (url, _) => url.EndsWith("/job/1", StringComparison.Ordinal)
            ? throw new InvalidOperationException("Page piégée")
            : Task.CompletedTask;
        await Nights(night, 1);

        Assert.DoesNotContain("failed", await night.Ended(source, "2027-01-11"), StringComparison.Ordinal);
    }

    // Un candidat cherche « monteur » à Kribi, où il n'y en a pas. La nuit range ce mot : plus personne ne trouve les monteurs du pays.
    [Fact]
    public async Task UC121_R2_nothing_in_one_town_does_not_hide_the_postings_of_the_country_from_everyone()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Api.Execute("""
            INSERT INTO trades (code, name_fr, name_en) VALUES ('7422', 'Installateur telecoms', 'Telecom installer'), ('8211', 'Assembleur', 'Assembler');
            INSERT INTO trade_names (name_key, trade_code, origin, created_at) VALUES ('monteur reseau', '7422', 'seed', now());
            """);
        await night.Source(Real);
        night.Site.Feed(Real, ("/job/1", "Monteur réseau"));
        night.Site.Structured(Real, "/job/1", "Monteur réseau");
        await Nights(night, 1);
        await Ready(night);
        var before = (await Count(night, "Monteur")).Offers;

        var attacker = (await Count(night, "Monteur", "Kribi")).Offers;
        await night.SearchedInVain("monteur", accounts: 1);
        night.Assistant.Code = "8211";
        await Nights(night, 1);

        Assert.Equal((1, 0, 1), (before, attacker, (await Count(night, "Monteur")).Offers));
        Assert.Equal("8211", await night.Text("SELECT trade_code FROM trade_names WHERE name_key = 'monteur'"));
    }

    // Le même effet sur une annonce de plus de trois nuits, au titre exactement cherché.
    [Fact]
    public async Task UC121_R2_a_learnt_name_also_reaches_the_older_postings_that_carry_it()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Api.Execute("INSERT INTO trades (code, name_fr, name_en) VALUES ('7119', 'Echafaudeur', 'Scaffolder')");
        await night.Source(Real);
        Post(night, Real, Page("Monteur échafaudeur", "Sawa", "Douala", "Montage"));
        await Nights(night, 5);
        await Ready(night);
        var before = (await Count(night, "Monteur échafaudeur")).Offers;

        await Count(night, "Monteur échafaudeur", "Kribi");
        await night.SearchedInVain("monteur échafaudeur", accounts: 1);
        night.Assistant.Code = "7119";
        await Nights(night, 1);

        Assert.Equal((1, 1), (before, (await Count(night, "Monteur échafaudeur")).Offers));
        Assert.Equal("7119", await night.Text("SELECT trade_code FROM trade_names WHERE name_key = 'monteur echafaudeur'"));
    }

    // Rien de ce que le candidat cherche ne va dans un journal, même quand la nuit l'envoie à l'IA.
    [Fact]
    public async Task UC122_R5_what_a_candidate_searches_is_in_no_log()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Api.Execute("INSERT INTO trades (code, name_fr, name_en) VALUES ('7119', 'Echafaudeur', 'Scaffolder')");
        await night.Source(Real);
        Post(night, Real, Page("Vigile", "Sawa", "Douala", "Garde"));
        await Nights(night, 1);
        await Ready(night);
        night.Assistant.Code = "7119";
        await Count(night, "Zorglubeur", "Kribi");
        await night.SearchedInVain("zorglubeur", accounts: 1);
        await Nights(night, 1);

        Assert.Equal("7119", await night.Text("SELECT trade_code FROM trade_names WHERE name_key = 'zorglubeur'"));

        Assert.NotEmpty(night.Logs.Entries);
        Assert.DoesNotContain(night.Logs.Entries, entry => entry.Text.Contains("zorglub", StringComparison.OrdinalIgnoreCase)
            || entry.Text.Contains("kribi", StringComparison.OrdinalIgnoreCase));
    }

    // Un seul appel raté sur les métiers des candidats, et aucun titre de site n'est rangé de la nuit.
    [Fact]
    public async Task UC121_R2_a_failed_call_on_the_searched_names_leaves_the_titles_of_the_sites_their_turn()
    {
        await using var night = await NightFixture.Start(postgres);
        await night.Api.Execute($"""
            INSERT INTO trades (code, name_fr, name_en) VALUES ('7119', 'Echafaudeur', 'Scaffolder');
            """);
        await night.Source(Real);
        night.Site.Feed(Real, ("/job/1", "Monteur échafaudeur"));
        night.Site.Structured(Real, "/job/1", "Monteur échafaudeur");
        await night.Night();
        await night.SearchedInVain("texte qui fait taire le modele", accounts: 2);
        await using var scope = night.Api.Factory.Services.CreateAsyncScope();
        var assistant = new SilencedBy("texte qui fait taire");
        var trades = new NightTrades(
            scope.ServiceProvider.GetRequiredService<INightWork>(), scope.ServiceProvider.GetRequiredService<ITradeNames>(),
            scope.ServiceProvider.GetRequiredService<IEmptySearchJobs>(), assistant,
            scope.ServiceProvider.GetRequiredService<ICommandDispatcher>());
        using var run = new NightRun(new DateOnly(2027, 1, 10), NightAiBudget.Of(300, new NightAiCalls(0, 0), 1));

        await trades.Run(run, TestContext.Current.CancellationToken);

        Assert.Contains(assistant.Asked, titles => titles.Contains("monteur echafaudeur"));
    }

    private static Task Ready(NightFixture night) =>
        night.Api.Execute("UPDATE prepared_countries SET ready_since = now() WHERE country_code = 'CM'");

    private static Task<JobSearchCountReadModel> Count(NightFixture night, string job, string town = "") =>
        night.Send(new CountJobSearchCommand(AdminApi.AdminId, new JobSearchQuery(job, town, "CM", "fr", null)));

    private sealed class SilencedBy(string text) : IPostingAssistant
    {
        public List<IReadOnlyList<string>> Asked { get; } = [];

        public Task<PostingAnswer> Read(string pageText, CancellationToken cancellationToken) => throw new AiUnavailable();

        public Task<IReadOnlyList<IReadOnlyList<string>>> Classify(
            IReadOnlyList<string> titles, IReadOnlyList<Trade> trades, CancellationToken cancellationToken)
        {
            Asked.Add(titles);
            return titles.Any(title => title.Contains(text, StringComparison.Ordinal))
                ? throw new AiUnavailable()
                : Task.FromResult<IReadOnlyList<IReadOnlyList<string>>>([.. titles.Select(_ => (IReadOnlyList<string>)[])]);
        }
    }
}