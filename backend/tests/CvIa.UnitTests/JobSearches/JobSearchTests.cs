using CvIa.Domain.Cv;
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

    [Fact]
    public void UC096_R13_an_account_has_a_limit_per_day_per_month_and_of_empty_searches()
    {
        JobSearchRules.CheckLimits(new JobSearchCounts(InDay: 9, EmptyInDay: 2, InMonth: 29));
        Assert.Throws<JobSearchDailyLimit>(() => JobSearchRules.CheckLimits(new JobSearchCounts(10, 0, 10)));
        Assert.Throws<JobSearchEmptyLimit>(() => JobSearchRules.CheckLimits(new JobSearchCounts(3, 3, 3)));
        Assert.Throws<JobSearchMonthlyLimit>(() => JobSearchRules.CheckLimits(new JobSearchCounts(0, 0, 30)));
    }

    [Fact]
    public void UC096_R5_old_expired_and_unsafe_offers_are_left_out()
    {
        var kept = JobPostings.Keep(
            [
                Found("Comptable") with { PostedOn = Today.AddDays(-31) },
                Found("Caissier") with { ExpiresOn = Today.AddDays(-1) },
                Found("Agent") with { Links = ["http://exemple.test/1", "javascript:alert(1)", "https://user@exemple.test/1", "https://192.168.1.1/admin", "https://localhost/x"] },
                Found(" ") with { PostedOn = Today },
                Found("Magasinier") with { PostedOn = null, ExpiresOn = Today },
                Found("Assistant") with { PostedOn = Today.AddDays(-30) },
            ],
            Today);

        Assert.Equal(["Magasinier", "Assistant"], kept.Select(p => p.Title));
    }

    [Fact]
    public void UC096_R5_the_same_offer_on_two_sites_is_shown_once_with_its_fullest_text()
    {
        var kept = JobPostings.Keep(
            [
                Found("Comptable H/F", "Groupe Wouri") with { Text = "Court." },
                Found("Comptable (h/f)", "GROUPE WOURI") with { Text = "Le même poste, avec toutes ses missions." },
                Found("Comptable", "Confidential") with { Text = "Un cabinet cherche un comptable." },
                Found("Comptable", "Entreprise") with { Text = "Une école cherche un comptable." },
            ],
            Today);

        Assert.Equal(["Le même poste, avec toutes ses missions.", "Un cabinet cherche un comptable.", "Une école cherche un comptable."], kept.Select(p => p.Text));
        // Un employeur qui ne donne pas son nom n'en a pas.
        Assert.Equal(["GROUPE WOURI", "", ""], kept.Select(p => p.Company));
    }

    [Fact]
    public void UC096_R5_ten_offers_at_most() =>
        Assert.Equal(10, JobPostings.Keep(Enumerable.Range(0, 15).Select(i => Found($"Poste {(char)('a' + i)}{(char)('a' + i)}")), Today).Count);

    [Fact]
    public void UC096_R7_the_link_loses_its_tracking_and_the_text_its_markup()
    {
        var posting = Assert.Single(JobPostings.Keep(
            [Found("Comptable") with { Links = ["https://Exemple.test/offres/1?utm_source=google&page=2"], Text = "<b>Missions</b> :\u0000\n\n  Tenir la caisse  " }],
            Today));

        Assert.Equal("https://exemple.test/offres/1?page=2", posting.Url);
        Assert.Equal("exemple.test", posting.Source);
        Assert.Equal("indeed.com.piege.test", Assert.Single(JobPostings.Keep([Found("Comptable") with { Links = ["https://www.indeed.com.piege.test/a"] }], Today)).Source);
        Assert.DoesNotContain('<', posting.Text);
        Assert.EndsWith("\nTenir la caisse", posting.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void UC096_R9_a_short_offer_says_so_and_still_opens_with_its_job_and_employer()
    {
        var posting = Assert.Single(JobPostings.Keep([Found("Comptable", "Groupe Wouri") with { Text = "Cabinet cherche comptable." }], Today));

        Assert.True(posting.IsShort);
        Assert.StartsWith("Comptable\nEntreprise : Groupe Wouri\nLieu : Douala\n", posting.ToOfferText(), StringComparison.Ordinal);
        Assert.EndsWith("Cabinet cherche comptable.", posting.ToOfferText(), StringComparison.Ordinal);
        Assert.False((posting with { Text = new string('a', 300) }).IsShort);
    }

    [Fact]
    public void UC096_R6_the_closest_offers_come_first_then_the_latest()
    {
        var postings = JobPostings.Keep(
            [
                Found("Ancien proche") with { PostedOn = Today.AddDays(-9) },
                Found("Sans date proche") with { PostedOn = null },
                Found("Sans avis") with { PostedOn = Today },
                Found("Récent proche") with { PostedOn = Today.AddDays(-1) },
                Found("Très proche") with { PostedOn = Today.AddDays(-20) },
            ],
            Today);
        OfferFit close = new(OfferFitLevels.Close, "");

        var ordered = JobSearchResults.Order(postings, [close, close, null, close, new OfferFit(OfferFitLevels.VeryClose, "")]);

        Assert.Equal(["Très proche", "Récent proche", "Ancien proche", "Sans date proche", "Sans avis"], ordered.Select(o => o.Posting.Title));
    }

    [Fact]
    public void UC096_R6_without_the_assistant_the_latest_comes_first()
    {
        var postings = JobPostings.Keep([Found("Ancien") with { PostedOn = Today.AddDays(-9) }, Found("Récent") with { PostedOn = Today }], Today);

        Assert.Equal(["Récent", "Ancien"], JobSearchResults.Order(postings, []).Select(o => o.Posting.Title));
    }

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
    public void UC096_R6_an_unsafe_reason_is_not_shown(string reason)
    {
        var fit = Assert.Single(OfferFitRules.Keep(
            Amina, [new OfferBrief("Comptable", "", "Appelez le 699 12 34 56")], [new OfferFitVerdict(0, OfferFitLevels.Close, reason, ["S0"])]));

        Assert.Equal(new OfferFit(OfferFitLevels.Close, ""), fit);
    }

    [Fact]
    public void UC096_R4_the_jobs_and_the_towns_come_from_the_cv()
    {
        Assert.Equal(["Comptable", "Aide-comptable"], JobSearchSuggestions.Jobs(Amina));
        Assert.Equal(["Douala", "Yaoundé", "Garoua"], JobSearchSuggestions.Towns(Amina, ["Yaoundé", "Garoua"]));
        Assert.Equal(["Yaoundé"], JobSearchSuggestions.Towns(null, ["Yaoundé"]));
    }

    private static JobSearchQuery Query(string job, string town) => new(job, town, "CM", "fr", TailoredCvId: null);

    private static FoundPosting Found(string title, string company = "Groupe Exemple") =>
        new(title, company, "Douala", "Une annonce.", ["https://exemple.test/offres/1"], Today, ExpiresOn: null);
}