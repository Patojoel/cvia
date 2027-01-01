using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;
using CvIa.Domain.Shared;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-119 R6 à R9 : contrôler une source, l'écarter et la remettre à contrôler.</summary>
public sealed class JobSourceControlTests
{
    private const string ListUrl = "https://a.exemple.test/offres";

    private static readonly Guid Admin = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");
    private static readonly Guid SourceId = Guid.Parse("0193d5a0-0000-7000-8000-000000000501");
    private static readonly Guid NewStep = Guid.Parse("0193d5a0-0000-7000-8000-000000000502");
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 31);

    private static JobSource Source(
        string? listUrl = ListUrl, string? mode = "html", string step = "to_check", SourceRobots? robots = null, SourceTerms? terms = null) =>
        JobSource.Restore(SourceId, version: 1, new JobSourceSnapshot(
            "CM", "Sawa", "Démo", SiteAddress.TryParse("https://a.exemple.test")!,
            new SourceAccess(listUrl, mode, null, null, null, Revision: 1),
            Guid.Parse("0193d5a0-0000-7000-8000-000000000500"), step, null, null, Now.AddDays(-1), robots, terms));

    private static SourceRobots Robots(string verdict = "allowed", string url = ListUrl) => new(url, verdict, null, Now);

    private static SourceTerms Terms(string verdict = "allowed") => new(verdict, "", "Awa", Today);

    [Theory]
    [InlineData(null, "html", "allowed", "allowed", "listUrl,robots")]
    [InlineData(ListUrl, null, "allowed", "allowed", "mode")]
    [InlineData(ListUrl, "browser", "allowed", "allowed", "mode")]
    [InlineData(ListUrl, "manual", "allowed", "allowed", "mode")]
    [InlineData(ListUrl, "html", null, "allowed", "robots")]
    [InlineData(ListUrl, "html", "unreachable", "allowed", "robots")]
    [InlineData(ListUrl, "html", "allowed", null, "terms")]
    [InlineData(ListUrl, "html", "allowed", "allowed", "")]
    public void UC119_R6_each_missing_answer_is_named(string? listUrl, string? mode, string? robots, string? terms, string missing)
    {
        var source = Source(listUrl, mode, robots: robots is null ? null : Robots(robots), terms: terms is null ? null : Terms(terms));

        Assert.Equal(missing, string.Join(",", source.Readiness.Missing));
        Assert.Empty(source.Readiness.Refusals);
    }

    [Fact]
    public void UC119_R6_a_verdict_of_another_address_does_not_count() =>
        Assert.Equal(["robots"], Source(robots: Robots(url: "https://a.exemple.test/ancienne"), terms: Terms()).Readiness.Missing);

    [Theory]
    [InlineData("forbidden", "allowed", "robots_forbidden")]
    [InlineData("allowed", "forbidden", "terms_forbidden")]
    public void UC119_R7_a_site_that_refuses_is_said_to_refuse(string robots, string terms, string refusal) =>
        Assert.Equal([refusal], Source(robots: Robots(robots), terms: Terms(terms)).Readiness.Refusals);

    [Fact]
    public void UC119_R8_conditions_that_ask_for_the_link_refuse_the_reading() =>
        Assert.Equal(["terms_link_required"], Source(robots: Robots(), terms: Terms("link_required")).Readiness.Refusals);

    [Fact]
    public void UC119_R9_silent_conditions_neither_miss_nor_refuse()
    {
        var readiness = Source(robots: Robots(), terms: Terms("silent")).Readiness;

        Assert.Empty(readiness.Missing);
        Assert.Empty(readiness.Refusals);
    }

    [Theory]
    [InlineData("https://a.exemple.test/nouvelle", "html", 2, false)]
    [InlineData(ListUrl, "rss", 2, true)]
    [InlineData(ListUrl, "html", 1, true)]
    public void UC119_R11_a_new_address_or_mode_is_a_new_revision_and_the_old_address_loses_its_verdict(
        string listUrl, string mode, int revision, bool keepsRobots)
    {
        var source = Source(robots: Robots());

        source.ChangeAccess(listUrl, mode, null, "/job/", null, NewStep, Admin, Now);

        Assert.Equal(revision, source.Access.Revision);
        Assert.Equal(keepsRobots, source.Robots is not null);
    }

    [Theory]
    [InlineData("silent", "https://autre.exemple.test/offres", false)]
    [InlineData("allowed", "https://emplois.a.exemple.test/offres", false)]
    [InlineData("allowed", "https://www.a.exemple.test/offres", true)]
    [InlineData("allowed", "https://a.exemple.test/carrieres", true)]
    [InlineData("forbidden", "https://autre.exemple.test/offres", true)]
    [InlineData("link_required", "https://autre.exemple.test/offres", true)]
    public void UC119_R6_conditions_read_on_one_site_do_not_cover_another(string verdict, string listUrl, bool kept)
    {
        var source = Source(robots: Robots(), terms: Terms(verdict));

        source.ChangeAccess(listUrl, "html", null, null, null, NewStep, Admin, Now);

        Assert.Equal(kept, source.Terms is not null);
        Assert.Equal(!kept, source.Readiness.Missing.Contains("terms"));
    }

    [Fact]
    public void UC119_R6_without_a_list_address_the_conditions_were_read_on_the_site_itself()
    {
        var source = Source(listUrl: null, terms: Terms());

        source.ChangeAccess(ListUrl, "html", null, null, null, NewStep, Admin, Now);

        Assert.NotNull(source.Terms);
    }

    [Fact]
    public void UC119_R1_the_journal_does_not_keep_what_follows_the_path_of_an_address()
    {
        var source = Source();

        source.ChangeAccess(ListUrl + "?api_key=a-taire#a-taire", "html", null, null, null, NewStep, Admin, Now);

        var told = Assert.IsType<JobSourceChanged>(Assert.Single(source.PullEvents()));
        Assert.Equal(new AuditedChange("listUrl", ListUrl, ListUrl), Assert.Single(told.Changes));
    }

    [Fact]
    public void UC119_R1_a_change_of_access_is_told_to_the_journal_once_without_the_request_body()
    {
        var source = Source();

        Assert.True(source.ChangeAccess(ListUrl, "api", "Workday", null, "{\"secret\":1}", NewStep, Admin, Now));
        var told = Assert.IsType<JobSourceChanged>(Assert.Single(source.PullEvents()));
        Assert.False(source.ChangeAccess(ListUrl, "api", "Workday", null, "{\"secret\":1}", NewStep, Admin, Now));

        Assert.Empty(source.PullEvents());
        Assert.Equal(("job_source.changed", SourceId.ToString()), (told.Action, told.TargetId));
        Assert.Equal(["mode", "platform", "requestBody"], told.Changes.Select(c => c.Field));
        Assert.DoesNotContain(told.Changes, c => c.Before?.Contains("secret", StringComparison.Ordinal) == true
            || c.After?.Contains("secret", StringComparison.Ordinal) == true);
    }

    [Theory]
    [InlineData("ftp://a.exemple.test/offres")]
    [InlineData("http://127.0.0.1/offres")]
    [InlineData("https://moi:secret@a.exemple.test/offres")]
    [InlineData("https://a.exemple.test:6379/offres")]
    [InlineData("offres")]
    public void UC119_R6_the_list_address_is_a_public_web_page(string listUrl) =>
        Assert.Throws<JobSourceLinkInvalid>(() => Source().ChangeAccess(listUrl, "html", null, null, null, NewStep, Admin, Now));

    [Theory]
    [InlineData("https://emplois.wd3.myworkdayjobs.com/fr")]
    [InlineData("https://recrutement.autre-domaine.test/postes")]
    public void UC119_R6_the_list_may_be_on_another_public_site(string listUrl)
    {
        var source = Source();

        source.ChangeAccess(listUrl, "api", null, null, null, NewStep, Admin, Now);

        Assert.Equal(listUrl, source.Access.ListUrl);
    }

    [Fact]
    public void UC119_R6_an_unknown_mode_or_a_setting_too_long_is_refused()
    {
        Assert.Throws<JobSourceAccessInvalid>(() => Source().ChangeAccess(ListUrl, "pdf", null, null, null, NewStep, Admin, Now));
        Assert.Throws<JobSourceAccessInvalid>(() => Source().ChangeAccess(ListUrl, "html", new string('x', 51), null, null, NewStep, Admin, Now));
    }

    [Fact]
    public void UC119_R6_the_conditions_are_noted_with_their_reader_and_date_once()
    {
        var source = Source();

        Assert.True(source.ReviewTerms("silent", " Rien  sur les robots ", "Awa Ndiaye", Today, NewStep, Admin, Now));
        var told = Assert.IsType<JobSourceChanged>(Assert.Single(source.PullEvents()));
        Assert.False(source.ReviewTerms("silent", "Rien sur les robots", "Awa Ndiaye", Today, NewStep, Admin, Now));

        Assert.Equal(new SourceTerms("silent", "Rien sur les robots", "Awa Ndiaye", Today), source.Terms);
        Assert.Equal(
            [new AuditedChange("terms", null, "silent"), new AuditedChange("reviewedOn", null, "2026-12-31")], told.Changes);
    }

    [Theory]
    [InlineData("peut-être", "Awa", 0)]
    [InlineData("silent", "  ", 0)]
    [InlineData("silent", "Awa", 2)]
    public void UC119_R6_conditions_without_reader_or_from_the_future_are_refused(string verdict, string reader, int daysAhead) =>
        Assert.Throws<JobSourceTermsInvalid>(() => Source().ReviewTerms(verdict, null, reader, Today.AddDays(daysAhead), NewStep, Admin, Now));

    [Fact]
    public void UC119_R6_a_robots_verdict_is_kept_for_the_exact_address_and_told_when_it_changes()
    {
        var source = Source();

        source.RecordRobots(ListUrl, new RobotsCheck("allowed", 10), NewStep, Admin, Now);
        var told = Assert.IsType<JobSourceChanged>(Assert.Single(source.PullEvents()));
        source.RecordRobots(ListUrl, new RobotsCheck("allowed", 10), NewStep, Admin, Now.AddHours(1));

        Assert.Empty(source.PullEvents());
        Assert.Equal(new SourceRobots(ListUrl, "allowed", 10, Now.AddHours(1)), source.Robots);
        Assert.Equal([new AuditedChange("robots", null, "allowed"), new AuditedChange("crawlDelay", null, "10")], told.Changes);
    }

    [Fact]
    public void UC119_R6_a_verdict_read_for_an_address_changed_meanwhile_is_refused() =>
        Assert.ThrowsAny<CvIa.Domain.Shared.Errors.ConflictError>(
            () => Source().RecordRobots("https://a.exemple.test/ancienne", new RobotsCheck("allowed", null), NewStep, Admin, Now));

    [Theory]
    [InlineData("to_check")]
    [InlineData("active")]
    [InlineData("stopped")]
    [InlineData("broken")]
    public void UC119_R7_a_source_is_discarded_from_any_other_step_with_a_reason(string step)
    {
        var source = Source(step: step);

        Assert.True(source.Discard("Le site refuse les robots", NewStep, Admin, Now));

        Assert.Equal(("discarded", "Le site refuse les robots", NewStep, Admin), (source.Step, source.StepReason, source.StepId, source.StepRequestedBy));
        var events = source.PullEvents();
        // Le journal de l'administrateur, et l'annonce de l'écart qui retire ses annonces.
        Assert.Equal(2, events.Count);
        Assert.Single(events.OfType<JobSourceDiscarded>());
        var told = Assert.Single(events.OfType<JobSourceStepChanged>());
        Assert.Equal((step, "discarded", "Le site refuse les robots"), (told.Before, told.After, told.Reason));
    }

    [Fact]
    public void UC119_R7_discarding_twice_applies_once_and_a_reason_is_required()
    {
        Assert.False(Source(step: "discarded").Discard("Encore", NewStep, Admin, Now));
        Assert.Throws<JobSourceReasonRequired>(() => Source().Discard("  ", NewStep, Admin, Now));
    }

    [Fact]
    public void UC119_R7_only_a_written_agreement_puts_a_discarded_source_back_to_check()
    {
        var source = Source(step: "discarded");

        Assert.Throws<JobSourceReasonRequired>(() => source.Reopen(null, NewStep, Admin, Now));
        Assert.True(source.Reopen("Accord du 2 janvier, signé par le site", NewStep, Admin, Now));
        Assert.False(source.Reopen("Accord du 2 janvier, signé par le site", NewStep, Admin, Now));

        Assert.Equal(("to_check", "Accord du 2 janvier, signé par le site"), (source.Step, source.StepReason));
        Assert.Single(source.PullEvents());
    }

    [Theory]
    [InlineData("active")]
    [InlineData("stopped")]
    [InlineData("broken")]
    public void UC119_R7_a_source_that_is_not_discarded_cannot_be_put_back_to_check(string step) =>
        Assert.Throws<JobSourceStepRefused>(() => Source(step: step).Reopen("Accord", NewStep, Admin, Now));
}