using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobCatalog.Errors;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-119 R11 à R13 : activer, arrêter, et revenir à contrôler.</summary>
public sealed class JobSourceActivationTests
{
    private const string ListUrl = "https://a.exemple.test/offres";

    private static readonly Guid Admin = Guid.Parse("0193d5a0-0000-7000-8000-00000000ad01");
    private static readonly Guid NewStep = Guid.Parse("0193d5a0-0000-7000-8000-000000000502");
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 31);

    private static JobSource Source(string step = "to_check", string? robots = "allowed", string? terms = "silent") =>
        JobSource.Restore(Guid.Parse("0193d5a0-0000-7000-8000-000000000501"), version: 1, new JobSourceSnapshot(
            "CM", "Sawa", "Démo", SiteAddress.TryParse("https://a.exemple.test")!,
            new SourceAccess(ListUrl, "html", null, null, null, Revision: 1),
            Guid.Parse("0193d5a0-0000-7000-8000-000000000500"), step, null, null, Now.AddDays(-1),
            robots is null ? null : new SourceRobots(ListUrl, robots, null, Now),
            terms is null ? null : new SourceTerms(terms, "", "Awa", Today)));

    [Fact]
    public void UC119_R11_a_checked_and_tried_source_is_activated_once()
    {
        var source = Source();

        Assert.True(source.Activate(hasSuccessfulTrial: true, NewStep, Admin, Now));
        Assert.False(source.Activate(hasSuccessfulTrial: true, NewStep, Admin, Now));
        Assert.Equal("active", source.Step);
    }

    [Theory]
    [InlineData("allowed", "silent", false, typeof(JobSourceNotReady))]
    [InlineData("allowed", null, true, typeof(JobSourceNotReady))]
    [InlineData("forbidden", "silent", true, typeof(JobSourceReadingRefused))]
    [InlineData("allowed", "forbidden", true, typeof(JobSourceReadingRefused))]
    public void UC119_R11_activation_is_refused_when_something_is_missing_or_refuses(
        string? robots, string? terms, bool hasTrial, Type error) =>
        Assert.Throws(error, () => Source(robots: robots, terms: terms).Activate(hasTrial, NewStep, Admin, Now));

    [Fact]
    public void UC119_R11_a_discarded_source_is_not_activated() =>
        Assert.Throws<JobSourceStepRefused>(() => Source("discarded").Activate(true, NewStep, Admin, Now));

    [Theory]
    [InlineData("active")]
    [InlineData("broken")]
    public void UC119_R13_an_active_or_broken_source_is_stopped(string step)
    {
        var source = Source(step);

        Assert.True(source.Stop(null, NewStep, Admin, Now));
        Assert.False(source.Stop(null, NewStep, Admin, Now));
        Assert.Equal("stopped", source.Step);
    }

    [Fact]
    public void UC119_R13_a_source_never_activated_is_not_stopped() =>
        Assert.Throws<JobSourceStepRefused>(() => Source().Stop(null, NewStep, Admin, Now));

    [Fact]
    public void UC119_R11_another_address_sends_an_active_source_back_to_check()
    {
        var source = Source("active");

        source.ChangeAccess("https://a.exemple.test/carrieres", "html", null, null, null, NewStep, Admin, Now);

        Assert.Equal(("to_check", JobSource.AccessChanged), (source.Step, source.StepReason));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void UC119_R11_a_noted_refusal_sends_an_active_source_back_to_check(bool isRobots)
    {
        var source = Source("active");

        if (isRobots)
        {
            source.RecordRobots(ListUrl, new RobotsCheck("forbidden", null), NewStep, Admin, Now);
        }
        else
        {
            source.ReviewTerms("forbidden", null, "Awa", Today, NewStep, Admin, Now);
        }

        Assert.Equal(("to_check", JobSource.ReadingNowRefused), (source.Step, source.StepReason));
    }

    [Fact]
    public void UC119_R7_a_refusal_of_the_site_sends_an_active_source_back_to_check_and_refuses_activation()
    {
        var source = Source("active");

        source.RefuseBySite(NewStep, Admin, Now);

        Assert.Equal(("to_check", JobSource.ReadingNowRefused), (source.Step, source.StepReason));
        Assert.Equal(["site_blocked"], source.Readiness.Refusals);
        Assert.Throws<JobSourceReadingRefused>(() => source.Activate(true, NewStep, Admin, Now));
    }

    [Theory]
    [InlineData("platform")]
    [InlineData("requestBody")]
    public void UC119_R11_another_program_or_body_is_another_revision(string changed)
    {
        var source = Source("active");

        source.ChangeAccess(
            ListUrl, "html", changed == "platform" ? "Workday" : null, null, changed == "requestBody" ? "{}" : null, NewStep, Admin, Now);

        Assert.Equal((2, "to_check"), (source.Access.Revision, source.Step));
    }

    [Fact]
    public void UC119_R11_a_link_filter_keeps_the_revision()
    {
        var source = Source("active");

        source.ChangeAccess(ListUrl, "html", null, "/job/", null, NewStep, Admin, Now);

        Assert.Equal((1, "active"), (source.Access.Revision, source.Step));
    }

    [Fact]
    public void UC119_R7_a_reopened_source_is_checked_and_tried_again()
    {
        var source = Source("discarded");

        source.Reopen("Accord écrit du site", NewStep, Admin, Now);

        Assert.Equal(2, source.Access.Revision);
        Assert.Null(source.Robots);
        Assert.Contains("robots", source.Readiness.Missing);
    }

    [Theory]
    [InlineData("forbidden", "allowed")]
    [InlineData("link_required", "silent")]
    public void UC119_R7_a_refusal_in_the_terms_is_lifted_with_a_note_only(string before, string after)
    {
        var source = Source(terms: before);

        Assert.Throws<JobSourceReasonRequired>(() => source.ReviewTerms(after, "  ", "Awa", Today, NewStep, Admin, Now));
        Assert.True(source.ReviewTerms(after, "Nouvelles conditions du 30 décembre", "Awa", Today, NewStep, Admin, Now));
    }
}