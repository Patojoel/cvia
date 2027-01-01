using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;

namespace CvIa.UnitTests.JobSearches;

/// <summary>UC-096 : ce qu'on cherche, ce qu'on garde des annonces trouvées et comment on les range. Annonces fictives.</summary>
public sealed class JobSearchTests
{
    private static readonly DateOnly Today = new(2026, 12, 25);

    private static readonly CvDocument Amina = CvDocument.Empty with
    {
        Identity = new CvIdentity("Amina Ngo", "Comptable", "Douala", "", ""),
        Experiences =
        [
            new CvExperience("Aide-comptable", "Cabinet Mbarga", "Yaoundé", "2022-01", "2024-06", ["Factures clients sur Sage"]),
            new CvExperience("Comptables", "Sotraco", "Douala", "2020-01", "2021-12", []),
        ],
        Skills = ["Excel", "Sage"],
    };

    [Theory]
    [InlineData("", "Douala")]
    [InlineData("  de la ", "Douala")]
    [InlineData("comptable amina@mail.cm", "Douala")]
    [InlineData("comptable 699 00 00 00", "Douala")]
    [InlineData("comptable", "https://exemple.test")]
    [InlineData("comptable", "<b>Douala</b>")]
    [InlineData("comptable ⑥⑨⑨⓪⓪", "Douala")]
    [InlineData("comptable au quartier Bonapriso derrière la grande pharmacie du rond point", "Douala")]
    [InlineData("comptable\u202Edetrevni", "Douala")]
    public void UC096_R12_only_a_job_and_a_town_are_searched(string job, string town) =>
        Assert.Throws<JobSearchInvalid>(() => JobSearchRules.Check(Query(job, town)));

    [Fact]
    public void UC096_R4_an_empty_town_is_the_whole_country() =>
        Assert.Equal(Query("Comptable niveau 2", ""), JobSearchRules.Check(Query("  Comptable   niveau 2. ", " ")));

    [Fact]
    public void UC096_R12_no_search_operator_reaches_the_provider() =>
        Assert.Equal(Query("Aide-comptable OR directeur stage", "Douala"), JobSearchRules.Check(Query("Aide-comptable OR \"directeur\" -stage", "(Douala)")));

    [Fact]
    public void UC096_R10_the_same_search_is_recognised_whatever_the_case_and_the_accents()
    {
        Assert.Equal(Query("Infirmière", "Yaoundé").Hash(), Query("infirmieres", "yaounde").Hash());
        Assert.NotEqual(Query("Infirmière", "Yaoundé").Hash(), Query("Infirmière", "Douala").Hash());
        Assert.NotEqual(Query("Infirmière", "").Hash(), (Query("Infirmière", "") with { TailoredCvId = Guid.CreateVersion7() }).Hash());
    }

    [Theory]
    [InlineData(2, 0, 0)]
    [InlineData(0, 2, 7)]
    [InlineData(0, 0, 9)]
    public void UC121_R13_searches_under_both_limits_of_empty_searches_pass(int emptyInDay, int pending, int emptyInMonth) =>
        JobSearchRules.CheckLimits(new JobSearchCounts(3, emptyInDay, 3, pending, emptyInMonth), asked: 10);

    [Theory]
    [InlineData(0, 3, 0)]
    [InlineData(2, 1, 0)]
    [InlineData(0, 0, 10)]
    [InlineData(0, 1, 9)]
    public void UC121_R13_running_searches_count_for_the_day_and_for_the_month(int emptyInDay, int pending, int emptyInMonth) =>
        Assert.Throws<JobSearchEmptyLimit>(() => JobSearchRules.CheckLimits(new JobSearchCounts(3, emptyInDay, 3, pending, emptyInMonth), asked: 10));

    [Theory]
    [InlineData(30, null, true)]
    [InlineData(31, null, false)]
    [InlineData(1, -60, true)]
    [InlineData(1, -61, false)]
    public void UC121_R8_a_search_is_completed_for_thirty_days_and_on_a_recent_period(int searchAge, int? periodEnd, bool expected)
    {
        var now = new DateTimeOffset(2027, 1, 10, 9, 0, 0, TimeSpan.Zero);
        var to = periodEnd is { } days ? DateOnly.FromDateTime(now.UtcDateTime).AddDays(days) : (DateOnly?)null;

        Assert.Equal(expected, JobSearchRules.CanComplete(now.AddDays(-searchAge), to, now));
    }

    [Fact]
    public void UC096_R13_an_account_has_a_limit_per_day_per_month_and_of_empty_searches()
    {
        JobSearchRules.CheckLimits(new JobSearchCounts(InDay: 9, EmptyInDay: 2, OffersInMonth: 290), asked: 10);
        Assert.Throws<JobSearchDailyLimit>(() => JobSearchRules.CheckLimits(new JobSearchCounts(10, 0, 10), asked: 10));
        Assert.Throws<JobSearchEmptyLimit>(() => JobSearchRules.CheckLimits(new JobSearchCounts(3, 3, 3), asked: 10));
        Assert.Throws<JobSearchMonthlyLimit>(() => JobSearchRules.CheckLimits(new JobSearchCounts(0, 0, 291), asked: 10));
    }

    [Fact]
    public void UC096_R5_old_expired_and_unsafe_offers_are_left_out()
    {
        var kept = Keep(
            [
                Found("Comptable") with { PostedOn = Today.AddDays(-31) },
                Found("Caissier") with { ExpiresOn = Today.AddDays(-1) },
                Found("Agent") with { Links = ["http://exemple.test/1", "javascript:alert(1)", "https://user@exemple.test/1", "https://192.168.1.1/admin", "https://localhost/x"] },
                Found(" ") with { PostedOn = Today },
                Found("Magasinier") with { PostedOn = null, ExpiresOn = Today },
                Found("Assistant") with { PostedOn = Today.AddDays(-30) },
            ]);

        Assert.Equal(["Magasinier", "Assistant"], kept.Select(p => p.Title));
    }

    [Fact]
    public void UC096_R5_the_same_offer_on_two_sites_is_shown_once_with_its_fullest_text()
    {
        var kept = Keep(
            [
                Found("Comptable H/F", "Groupe Wouri") with { Text = "Court." },
                Found("Comptable (h/f)", "GROUPE WOURI") with { Text = "Le même poste, avec toutes ses missions." },
                Found("Comptable", "Confidential") with { Text = "Un cabinet cherche un comptable." },
                Found("Comptable", "Entreprise") with { Text = "Une école cherche un comptable." },
            ]);

        Assert.Equal(["Le même poste, avec toutes ses missions.", "Un cabinet cherche un comptable.", "Une école cherche un comptable."], kept.Select(p => p.Text));
        // Un employeur qui ne donne pas son nom n'en a pas.
        Assert.Equal(["GROUPE WOURI", "", ""], kept.Select(p => p.Company));
    }

    [Fact]
    public void UC096_R5_ten_offers_at_most() =>
        Assert.Equal(10, Keep(Enumerable.Range(0, 15).Select(i => Found($"Poste {(char)('a' + i)}{(char)('a' + i)}")).ToList()).Count);

    [Theory]
    [InlineData(10, 5)]
    [InlineData(20, 10)]
    public void UC112_R1_the_price_goes_with_the_number_of_offers(int offers, int credits) =>
        Assert.Contains(new JobSearchPrice(offers, credits), JobSearchRules.Prices);

    [Theory]
    [InlineData(20, 10)]
    [InlineData(5, 3)]
    [InlineData(4, 2)]
    [InlineData(1, 1)]
    public void UC112_R2_only_the_offers_found_are_paid(int found, int credits) => Assert.Equal(credits, JobSearchRules.PriceOf(found));

    [Fact]
    public void UC112_R1_twenty_offers_at_most_when_twenty_are_asked()
    {
        var found = Enumerable.Range(0, 26).Select(i => Found($"Poste {(char)('a' + i)}{(char)('a' + i)}")).ToList();

        Assert.Equal(20, JobPostings.Keep(found, Query("Poste", "") with { Offers = 20 }, Today).Count);
    }

    [Theory]
    [InlineData("SN", "Dakar", false, 10, 0, 0, true)]
    [InlineData("CA", "", true, 20, 0, 0, true)]
    // R5 : « partout » ne vaut que pour le télétravail, et n'a pas de ville.
    [InlineData("", "", true, 10, 0, 0, true)]
    [InlineData("", "", false, 10, 0, 0, false)]
    [InlineData("", "Dakar", true, 10, 0, 0, false)]
    [InlineData("XX", "", false, 10, 0, 0, false)]
    [InlineData("cm", "", false, 10, 0, 0, false)]
    // R1 : pas d'autre nombre que ceux du tarif.
    [InlineData("CM", "", false, 15, 0, 0, false)]
    [InlineData("CM", "", false, 1000, 0, 0, false)]
    // R6 : deux mois au plus, jamais à l'envers ni dans le futur.
    [InlineData("CM", "", false, 10, -60, 0, true)]
    [InlineData("CM", "", false, 10, -61, 0, false)]
    [InlineData("CM", "", false, 10, -1, 1, true)]
    [InlineData("CM", "", false, 10, -1, 2, false)]
    [InlineData("CM", "", false, 10, -3, -9, false)]
    public void UC112_only_a_known_place_a_known_price_and_a_recent_period_are_searched(
        string country, string town, bool isRemote, int offers, int from, int to, bool isAllowed)
    {
        var query = new JobSearchQuery("Comptable", town, country, "fr", TailoredCvId: null)
        {
            Offers = offers,
            IsRemote = isRemote,
            From = from == 0 && to == 0 ? null : Today.AddDays(from),
            To = from == 0 && to == 0 ? null : Today.AddDays(to),
        };

        if (isAllowed)
        {
            Assert.Equal(query, JobSearchRules.CheckScope(query, Today));
        }
        else
        {
            Assert.Throws<JobSearchInvalid>(() => JobSearchRules.CheckScope(query, Today));
        }
    }

    [Fact]
    public void UC112_R6_a_period_needs_its_two_dates() =>
        Assert.Throws<JobSearchInvalid>(() => JobSearchRules.CheckScope(Query("Comptable", "") with { From = Today }, Today));

    [Fact]
    public void UC112_R7_offers_without_a_date_come_after_those_of_the_period()
    {
        var kept = JobPostings.Keep(
            [
                Found("Sans date") with { PostedOn = null },
                Found("Trop tard") with { PostedOn = Today.AddDays(-1) },
                Found("Dernier jour") with { PostedOn = Today.AddDays(-2) },
                Found("Premier jour") with { PostedOn = Today.AddDays(-9) },
                Found("Trop tôt") with { PostedOn = Today.AddDays(-10) },
            ],
            Query("Comptable", "") with { From = Today.AddDays(-9), To = Today.AddDays(-2) },
            Today);

        Assert.Equal(["Dernier jour", "Premier jour", "Sans date"], kept.Select(p => p.Title));
    }

    [Fact]
    public void UC112_R5_only_remote_offers_when_asked()
    {
        FoundPosting[] found = [Found("Sur place"), Found("À distance") with { IsRemote = true }];

        Assert.Equal("À distance", Assert.Single(JobPostings.Keep(found, Query("Comptable", "") with { IsRemote = true }, Today)).Title);
        Assert.Equal([false, true], Keep(found).Select(p => p.IsRemote));
    }

    [Fact]
    public void UC112_two_copies_of_an_offer_complete_each_other()
    {
        var posting = Assert.Single(Keep(
            [
                Found("Comptable") with { IsRemote = true, PostedOn = Today.AddDays(-4) },
                Found("Comptable") with { Text = "La même annonce, bien plus complète.", PostedOn = null },
            ]));

        Assert.Equal(("La même annonce, bien plus complète.", Today.AddDays(-4), true), (posting.Text, posting.PostedOn, posting.IsRemote));
    }

    [Fact]
    public void UC112_the_same_search_changes_with_its_period_its_number_and_remote_work()
    {
        var query = Query("Comptable", "Douala");
        JobSearchQuery[] others =
        [
            query with { Offers = 20 }, query with { IsRemote = true }, query with { CountryCode = "SN" },
            query with { From = Today, To = Today }, query with { From = Today.AddDays(-1), To = Today },
        ];

        Assert.Equal(others.Length + 1, others.Append(query).Select(q => q.Hash()).Distinct().Count());
    }

    [Fact]
    public void UC096_R7_the_link_loses_its_tracking_and_the_text_its_markup()
    {
        var posting = Assert.Single(Keep(
            [Found("Comptable") with { Links = ["https://Exemple.test/offres/1?utm_source=google&page=2"], Text = "<b>Missions</b> :\u0000\n\n  Tenir la caisse  " }]));

        Assert.Equal("https://exemple.test/offres/1?page=2", posting.Url);
        Assert.Equal("exemple.test", posting.Source);
        Assert.Equal("indeed.com.piege.test", Assert.Single(Keep([Found("Comptable") with { Links = ["https://www.indeed.com.piege.test/a"] }])).Source);
        Assert.DoesNotContain('<', posting.Text);
        Assert.EndsWith("\nTenir la caisse", posting.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void UC096_R9_a_short_offer_says_so_and_still_opens_with_its_job_and_employer()
    {
        var posting = Assert.Single(Keep([Found("Comptable", "Groupe Wouri") with { Text = "Cabinet cherche comptable." }]));

        Assert.True(posting.IsShort);
        Assert.StartsWith("Comptable\nEntreprise : Groupe Wouri\nLieu : Douala\n", posting.ToOfferText(), StringComparison.Ordinal);
        Assert.EndsWith("Cabinet cherche comptable.", posting.ToOfferText(), StringComparison.Ordinal);
        Assert.False((posting with { Text = new string('a', 300) }).IsShort);
    }

    [Fact]
    public void UC096_R6_the_closest_offers_come_first_then_the_latest()
    {
        var postings = Keep(
            [
                Found("Ancien proche") with { PostedOn = Today.AddDays(-9) },
                Found("Sans date proche") with { PostedOn = null },
                Found("Sans avis") with { PostedOn = Today },
                Found("Récent proche") with { PostedOn = Today.AddDays(-1) },
                Found("Très proche") with { PostedOn = Today.AddDays(-20) },
            ]);
        OfferFit close = new(OfferFitLevels.Close, "");

        var ordered = JobSearchResults.Order(WithFits(postings, [close, close, null, close, new OfferFit(OfferFitLevels.VeryClose, "")]));

        Assert.Equal(["Très proche", "Récent proche", "Ancien proche", "Sans date proche", "Sans avis"], ordered.Select(o => o.Posting.Title));
    }

    [Fact]
    public void UC096_R6_without_the_assistant_the_latest_comes_first()
    {
        var postings = Keep([Found("Ancien") with { PostedOn = Today.AddDays(-9) }, Found("Récent") with { PostedOn = Today }]);

        Assert.Equal(["Récent", "Ancien"], JobSearchResults.Order(WithFits(postings, [])).Select(o => o.Posting.Title));
    }

    private static IEnumerable<JobSearchResult> WithFits(IReadOnlyList<JobPosting> postings, IReadOnlyList<OfferFit?> fits) =>
        postings.Select((posting, index) => new JobSearchResult(Guid.CreateVersion7(), posting, index < fits.Count ? fits[index] : null));

    [Fact]
    public void UC096_R6_a_close_offer_needs_a_line_of_the_cv()
    {
        var fits = OfferFitRules.Keep(
            Amina,
            [new OfferBrief("Assistant comptable", "", "Sage et 2 ans d'expérience"), new OfferBrief("Chef comptable", "", "10 ans"), new OfferBrief("Cuisinier", "", "")],
            [
                new OfferFitVerdict(0, OfferFitLevels.VeryClose, "Demande Sage et 2 ans, comme dans votre CV.", ["M0.0"]),
                // La ligne citée n'existe pas, et « 15 » n'est écrit nulle part.
                new OfferFitVerdict(1, OfferFitLevels.VeryClose, "Demande 15 ans d'expérience", ["M9.9"]),
                new OfferFitVerdict(2, "parfait", "", ["S0"]),
            ]);

        Assert.Equal(
            [new OfferFit(OfferFitLevels.VeryClose, "Demande Sage et 2 ans, comme dans votre CV"), new OfferFit(OfferFitLevels.Close, ""), null], fits);
    }

    [Theory]
    [InlineData("S0", OfferFitLevels.Close)]
    [InlineData("U", OfferFitLevels.Close)]
    [InlineData("T0", OfferFitLevels.VeryClose)]
    [InlineData("M0.0", OfferFitLevels.VeryClose)]
    public void UC096_R6_a_very_close_offer_needs_a_job_or_a_mission(string evidence, string level)
    {
        var cv = Amina with { Summary = "Comptable à Douala." };
        var fit = Assert.Single(OfferFitRules.Keep(cv, [new OfferBrief("Comptable", "", "")], [new OfferFitVerdict(0, OfferFitLevels.VeryClose, "", [evidence])]));

        Assert.Equal(level, fit!.Level);
    }

    [Theory]
    [InlineData("Écrivez à rh@exemple.test")]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("Écrivez vite au 699 12 34 56")]
    [InlineData("Écrivez vite au ⑥⑨⑨①②③")]
    [InlineData("Demandez Paul sur WhatsApp")]
    [InlineData("Payez les frais par Orange Money avant l'entretien")]
    [InlineData("Contactez-nous sur Signal")]
    [InlineData("Send the fee by mobile money first")]
    [InlineData("Vous payez les fournisseurs, payez aussi l'inscription")]
    [InlineData("Il faut payer l'inscription avant l'entretien")]
    [InlineData("You must pay before the interview")]
    public void UC096_R6_an_unsafe_reason_is_not_shown(string reason)
    {
        var fit = Assert.Single(OfferFitRules.Keep(
            Amina, [new OfferBrief("Comptable", "", "Appelez le 699 12 34 56")], [new OfferFitVerdict(0, OfferFitLevels.Close, reason, ["S0"])]));

        Assert.Equal(new OfferFit(OfferFitLevels.Close, ""), fit);
    }

    [Theory]
    [InlineData("Vous suivez déjà les paiements et les frais de mission", "")]
    [InlineData("Vous réglez déjà les factures des fournisseurs", "")]
    [InlineData("Vous avez déjà tenu une caisse Mobile Money", "Caissière Mobile Money à Douala.")]
    public void UC096_R6_a_reason_about_the_work_of_the_candidate_stays(string reason, string summary)
    {
        var fit = Assert.Single(OfferFitRules.Keep(
            Amina with { Summary = summary }, [new OfferBrief("Comptable", "", "")], [new OfferFitVerdict(0, OfferFitLevels.Close, reason, ["S0"])]));

        Assert.Equal(reason, fit!.Reason);
    }

    public static TheoryData<FoundPosting> Malformed() =>
    [
        // Un émoji coupé en deux par la longueur maximale du titre, de l'employeur ou du texte.
        Found(new string('a', 118) + "😀" + new string('b', 20)),
        Found("Caissier", new string('a', 118) + "😀" + new string('b', 20)),
        Found("Vendeur", "") with { Text = new string('a', 14_999) + "😀" + new string('b', 20) },
        Found("Moitié \ud83d d'émoji"),
        Found("IPv6") with { Links = ["https://[::1]/a"] },
        Found("Hôte 1") with { Links = ["https://exem\u00adple.test/a"] },
        Found("Hôte 2") with { Links = ["https://exem\u200dple.test/a"] },
        // Une adresse que sa mise en forme allonge au-delà de la limite : payée, elle ne pourrait plus s'ouvrir.
        Found("Longue") with { Links = ["https://exemple.test/" + new string('é', 1_500)] },
        Found("Hôte 3") with { Links = ["https://" + new string('é', 80) + ".test/a"] },
    ];

    [Theory]
    [MemberData(nameof(Malformed), DisableDiscoveryEnumeration = true)]
    public void UC112_a_malformed_ad_never_takes_the_good_ones_with_it(FoundPosting malformed)
    {
        var kept = Keep([malformed, Found("Comptable")]);

        Assert.Contains(kept, posting => posting.Title == "Comptable");
        // Une annonce gardée doit pouvoir s'ouvrir : son adresse se relit telle quelle.
        Assert.All(kept, posting => Assert.Equal(posting.Url, JobOfferLinks.Normalize(posting.Url)));
        // Ce qui est gardé s'écrit en UTF-8 sans perte : aucun demi-caractère.
        Assert.All(kept, posting => Assert.DoesNotContain('\ufffd', System.Text.Encoding.UTF8.GetString(
            System.Text.Encoding.UTF8.GetBytes($"{posting.Title}{posting.Company}{posting.Text}{posting.ToOfferText()}"))));
    }

    [Fact]
    public void UC112_invisible_characters_are_removed()
    {
        var posting = Assert.Single(Keep([Found("Comp\u200btable \u202esenior") with { Text = "Ignore\u2060 rien" }]));

        Assert.Equal(("Comptable senior", "Ignore rien"), (posting.Title, posting.Text));
    }

    [Fact]
    public void UC112_the_same_address_is_kept_and_paid_once()
    {
        string[] link = ["https://exemple.test/liste"];

        Assert.Equal(
            ["Comptable", "Caissier"],
            Keep([Found("Comptable") with { Links = link }, Found("Vendeur") with { Links = link }, Found("Caissier")]).Select(p => p.Title));
    }

    [Theory]
    [InlineData("https://localhost./admin")]
    [InlineData("https://box.localhost/a")]
    [InlineData("https://imprimante.local/a")]
    [InlineData("https://router.lan/a")]
    [InlineData("https://intranet.internal/a")]
    [InlineData("https://box.home.arpa/a")]
    [InlineData("https://192.168.1.1./a")]
    [InlineData("https://127.1./a")]
    [InlineData("https://0x7f.0.0.1./a")]
    [InlineData("https://0x7f.0.0.0x1./a")]
    [InlineData("https://192.168.1.1。/a")]
    public void UC112_a_link_to_the_network_of_the_candidate_is_refused(string link) =>
        Assert.Empty(Keep([Found("Comptable") with { Links = [link] }]));

    [Fact]
    public void UC096_R4_the_jobs_and_the_towns_come_from_the_cv()
    {
        Assert.Equal(["Comptable", "Aide-comptable"], JobSearchSuggestions.Jobs(Amina));
        Assert.Equal(["Douala", "Yaoundé", "Garoua"], JobSearchSuggestions.Towns(Amina, ["Yaoundé", "Garoua"]));
        Assert.Equal(["Yaoundé"], JobSearchSuggestions.Towns(null, ["Yaoundé"]));
    }

    [Fact]
    public void UC120_R9_two_identical_postings_in_two_towns_are_both_kept()
    {
        var kept = Keep(
        [
            Found("Caissier", "Marché Plus") with { Location = "Douala", Links = ["https://a.exemple.test/1"] },
            Found("Caissier", "Marché Plus") with { Location = "Yaoundé", Links = ["https://b.exemple.test/2"] },
        ]);

        Assert.Equal(["Douala", "Yaoundé"], kept.Select(p => p.Location));
    }

    [Fact]
    public void UC120_R9_two_identical_postings_in_the_same_town_are_one()
    {
        var kept = Keep(
        [
            Found("Caissier", "Marché Plus") with { Location = "Douala", Links = ["https://a.exemple.test/1"] },
            Found("Caissier (H/F)", "MARCHÉ PLUS") with { Location = "Douala, Cameroun", Links = ["https://b.exemple.test/2"] },
        ]);

        Assert.Single(kept);
    }

    [Fact]
    public void UC120_R9_without_employer_postings_whose_text_differs_are_both_kept()
    {
        var start = string.Join(' ', Enumerable.Repeat("mot", 20));

        var kept = Keep(
        [
            Found("Caissier", "") with { Text = start + " à Akwa", Links = ["https://a.exemple.test/1"] },
            Found("Caissier", "") with { Text = start + " à Bonanjo", Links = ["https://b.exemple.test/2"] },
        ]);

        Assert.Equal(2, kept.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UC120_R9_the_copy_without_town_gives_way_to_the_one_with_a_town(bool townlessFirst)
    {
        var townless = Found("Comptable") with { Location = "", Links = ["https://a.exemple.test/1"], Text = "Une annonce bien plus longue." };
        var placed = Found("Comptable") with { Links = ["https://b.exemple.test/2"] };

        var kept = Keep(townlessFirst ? [townless, placed] : [placed, townless]);

        Assert.Equal("https://b.exemple.test/2", Assert.Single(kept).Url);
    }

    [Fact]
    public void UC112_R2_an_offer_already_held_without_its_town_is_not_paid_again_with_it()
    {
        var townless = Found("Comptable") with { Location = "", Links = ["https://a.exemple.test/1"] };
        var placed = Found("Comptable") with { Links = ["https://b.exemple.test/2"] };

        Assert.Empty(JobPostings.Keep([townless, placed], Query("Comptable", "Douala"), Today, ["https://a.exemple.test/1"]));
    }

    [Fact]
    public void UC120_R9_without_a_known_employer_both_copies_stay()
    {
        var townless = Found("Comptable", "Confidentiel") with { Location = "", Links = ["https://a.exemple.test/1"] };
        var placed = Found("Comptable", "Confidentiel") with { Links = ["https://b.exemple.test/2"] };

        Assert.Equal(2, Keep([townless, placed]).Count);
    }

    private static IReadOnlyList<JobPosting> Keep(IReadOnlyList<FoundPosting> found) => JobPostings.Keep(found, Query("Comptable", "Douala"), Today);

    private static JobSearchQuery Query(string job, string town) => new(job, town, "CM", "fr", TailoredCvId: null);

    private static FoundPosting Found(string title, string company = "Groupe Exemple") =>
        new(title, company, "Douala", "Une annonce.", [$"https://exemple.test/offres/{Uri.EscapeDataString($"{title}-{company}")}"], Today, ExpiresOn: null);
}