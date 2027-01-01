using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-120 R2 : le droit de lire une source la nuit.</summary>
public sealed class NightSourceRightsTests
{
    private const string ListUrl = "https://a.exemple.test/offres";

    private static readonly Guid NewStep = Guid.Parse("0193d5a0-0000-7000-8000-000000000502");
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 1, 0, 0, TimeSpan.Zero);

    private static JobSource Source(string step = "active", string? robots = "allowed", string? terms = "silent", bool isSiteBlocked = false) =>
        JobSource.Restore(Guid.Parse("0193d5a0-0000-7000-8000-000000000501"), version: 1, new JobSourceSnapshot(
            "CM", "Sawa", "Démo", SiteAddress.TryParse("https://a.exemple.test")!,
            new SourceAccess(ListUrl, "html", null, null, null, Revision: 2),
            Guid.Parse("0193d5a0-0000-7000-8000-000000000500"), step, null, null, Now.AddDays(-1),
            robots is null ? null : new SourceRobots(ListUrl, robots, null, Now),
            terms is null ? null : new SourceTerms(terms, "", "Awa", new DateOnly(2026, 12, 31)),
            isSiteBlocked));

    [Theory]
    [InlineData("active", "allowed", "silent", false, 2, true)]
    [InlineData("stopped", "allowed", "silent", false, 2, false)]
    [InlineData("active", "forbidden", "silent", false, 2, false)]
    [InlineData("active", null, "silent", false, 2, false)]
    [InlineData("active", "allowed", "forbidden", false, 2, false)]
    [InlineData("active", "allowed", "silent", true, 2, false)]
    [InlineData("active", "allowed", "silent", false, 1, false)]
    public void UC120_R2_a_source_is_read_only_while_active_checked_unrefused_and_unchanged(
        string step, string? robots, string? terms, bool isSiteBlocked, int revision, bool canBeRead) =>
        Assert.Equal(canBeRead, Source(step, robots, terms, isSiteBlocked).CanBeReadAtNight(revision));

    [Fact]
    public void UC120_R2_a_refusing_site_discards_the_source_without_an_administrative_fact()
    {
        var source = Source();

        Assert.True(source.DiscardByRefusal(isRobots: true, NewStep, Now));
        Assert.False(source.DiscardByRefusal(isRobots: true, NewStep, Now));

        Assert.Equal(("discarded", "Le site refuse les robots.", (Guid?)null), (source.Step, source.StepReason, source.StepRequestedBy));
        Assert.Empty(source.PullEvents().OfType<CvIa.Domain.Shared.IAdministrativeAction>());
    }
}