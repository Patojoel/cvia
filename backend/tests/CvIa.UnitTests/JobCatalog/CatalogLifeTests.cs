using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.Domain.Shared;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>La vie des annonces : pays prêt, source en panne ou écartée, deux langues, retrait.</summary>
public sealed class CatalogLifeTests
{
    private const string ListUrl = "https://a.exemple.test/offres";

    private static readonly Guid Admin = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");
    private static readonly Guid SourceId = Guid.Parse("0193d5a0-0000-7000-8000-000000000501");
    private static readonly Guid NewStep = Guid.Parse("0193d5a0-0000-7000-8000-000000000502");
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 1, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Day = new(2027, 1, 5);

    private static JobSource Source(string step = "active") =>
        JobSource.Restore(SourceId, version: 1, new JobSourceSnapshot(
            "CM", "Sawa", "Démo", SiteAddress.TryParse("https://a.exemple.test")!,
            new SourceAccess(ListUrl, "html", null, null, null, Revision: 1),
            Guid.Parse("0193d5a0-0000-7000-8000-000000000500"), step, null, null, Now.AddDays(-1),
            new SourceRobots(ListUrl, "allowed", null, Now.AddDays(-1)),
            new SourceTerms("silent", "", "Awa", new DateOnly(2026, 12, 31))));

    [Theory]
    [InlineData(5, 99, false)]
    [InlineData(4, 100, false)]
    [InlineData(5, 100, true)]
    public void UC119_R12_a_country_is_ready_at_five_active_sources_and_a_hundred_open_postings(int sources, int postings, bool isReady)
    {
        var country = PreparedCountry.Restore("CM", 1, readySince: null);

        var changed = country.Assess(sources, postings, minSources: 5, minPostings: 100, Now);

        Assert.Equal((isReady, isReady ? Now : (DateTimeOffset?)null), (changed, country.ReadySince));
    }

    [Theory]
    [InlineData(0, 1, true)]
    [InlineData(5, 0, false)]
    public void UC119_R12_a_ready_country_stays_so_while_it_has_an_open_posting(int sources, int postings, bool isStillReady)
    {
        var country = PreparedCountry.Restore("CM", 1, Now.AddDays(-9));

        var changed = country.Assess(sources, postings, minSources: 5, minPostings: 100, Now);

        Assert.Equal((!isStillReady, isStillReady ? Now.AddDays(-9) : (DateTimeOffset?)null), (changed, country.ReadySince));
    }

    [Theory]
    [InlineData(2, "active")]
    [InlineData(3, "broken")]
    public void UC120_R13_three_nights_in_a_row_in_failure_break_an_active_source(int nights, string step)
    {
        var source = Source();

        source.MarkBroken(nights, NewStep, Now);

        Assert.Equal(step, source.Step);
        Assert.Empty(source.PullEvents());
    }

    [Fact]
    public void UC120_R13_only_an_active_source_breaks()
    {
        var source = Source("stopped");

        Assert.False(source.MarkBroken(3, NewStep, Now));
        Assert.Equal("stopped", source.Step);
    }

    [Fact]
    public void UC119_R13_a_source_discarded_by_a_person_says_its_postings_must_leave()
    {
        var source = Source();

        source.Discard("Refus écrit.", NewStep, Admin, Now);

        Assert.Equal(new JobSourceDiscarded(SourceId, "CM", Now), Assert.Single(source.PullEvents().OfType<JobSourceDiscarded>()));
    }

    [Fact]
    public void UC120_R2_robots_refusing_at_night_is_kept_on_the_source_without_an_administrative_fact()
    {
        var source = Source();

        source.DiscardByRefusal(isRobots: true, NewStep, Now);

        Assert.Equal(["robots_forbidden"], source.Readiness.Refusals);
        Assert.Equal(new JobSourceDiscarded(SourceId, "CM", Now), Assert.Single(source.PullEvents()));
    }

    [Fact]
    public void UC120_R2_a_site_blocking_at_night_is_said_to_refuse()
    {
        var source = Source();

        source.DiscardByRefusal(isRobots: false, NewStep, Now);

        Assert.Equal(["site_blocked"], source.Readiness.Refusals);
    }

    private static PostingFace Face(string language, string company = "Sawa Santé", string town = "montreal", DateOnly? day = null) =>
        new(company, town, ["2221"], day ?? Day, Deadline: null, language, new PostingContact("rh@sawa.test", null));

    [Fact]
    public void UC120_R9_the_same_job_in_two_languages_is_one() =>
        Assert.True(Face("en", "SAWA SANTE").IsTranslationOf(Face("fr")));

    [Theory]
    [InlineData("fr", "Sawa Santé", "montreal", 5)]
    [InlineData("en", "Autre Employeur", "montreal", 5)]
    [InlineData("en", "Sawa Santé", "quebec", 5)]
    [InlineData("en", "Sawa Santé", "montreal", 6)]
    [InlineData("en", "", "montreal", 5)]
    public void UC120_R9_another_employer_town_or_day_or_the_same_language_stays_apart(
        string language, string company, string town, int day) =>
        Assert.False(Face(language, company, town, new DateOnly(2027, 1, day)).IsTranslationOf(Face("fr")));

    [Theory]
    [InlineData("RH@sawa.test", null, true)]
    [InlineData("rh@sawa.test", "+237699000000", false)]
    [InlineData("pirate@ailleurs.test", null, false)]
    [InlineData(null, "+237699000000", false)]
    [InlineData(null, null, false)]
    public void UC120_R9_a_translation_has_the_same_contact(string? email, string? phone, bool isOne) =>
        Assert.Equal(isOne, (Face("en") with { Contact = new PostingContact(email, phone) }).IsTranslationOf(Face("fr")));

    [Fact]
    public void UC120_R9_without_any_contact_a_translation_is_joined() =>
        Assert.True((Face("en") with { Contact = null }).IsTranslationOf(Face("fr") with { Contact = PostingContact.Contested }));

    [Fact]
    public void UC120_R9_without_a_date_nothing_is_joined() =>
        Assert.False((Face("en") with { PostedOn = null }).IsTranslationOf(Face("fr") with { PostedOn = null }));

    [Fact]
    public void UC119_R14_removing_a_posting_asks_for_a_reason_and_never_journals_a_contact()
    {
        var posting = new PublishedPosting(SourceId, "empreinte", "Comptable");

        Assert.Throws<JobSourceReasonRequired>(() => posting.Remove("  ", Admin, Now));
        posting.Remove("Demande de rh@sawa.test au +237 699 00 00 00", Admin, Now);

        var removed = Assert.IsType<CatalogPostingRemoved>(Assert.Single(posting.PullEvents()));
        Assert.Equal(("job_posting.removed", "Demande de au"), (removed.Action, removed.Reason));
        Assert.Equal([new AuditedChange("title", "Comptable", null)], removed.Changes);
    }
}