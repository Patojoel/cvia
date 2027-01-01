using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-120 R1, R10 et les mots de recherche (UC-121 R2) : les règles pures du passage de nuit.</summary>
public sealed class NightRulesTests
{
    private static readonly NightSchedule Douala = new(TimeZoneInfo.FindSystemTimeZoneById("Africa/Douala"), 0, 5);

    [Theory]
    [InlineData("2027-01-09T22:59:00Z", false, "2027-01-09")]
    [InlineData("2027-01-09T23:00:00Z", true, "2027-01-10")]
    [InlineData("2027-01-10T03:59:00Z", true, "2027-01-10")]
    [InlineData("2027-01-10T04:00:00Z", false, "2027-01-10")]
    public void UC120_R1_the_night_runs_from_midnight_to_five_in_Cameroon(string now, bool isOpen, string night)
    {
        var at = DateTimeOffset.Parse(now, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal((isOpen, night), (Douala.IsOpen(at), Douala.NightOf(at).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Fact]
    public void UC120_R1_the_night_ends_at_five_local_time()
    {
        var at = new DateTimeOffset(2027, 1, 9, 23, 30, 0, TimeSpan.Zero);

        Assert.Equal(new DateTimeOffset(2027, 1, 10, 4, 0, 0, TimeSpan.Zero), Douala.EndsAt(at));
        Assert.Equal(new DateTimeOffset(2027, 1, 9, 23, 0, 0, TimeSpan.Zero), Douala.StartOfDay(new DateOnly(2027, 1, 10)));
    }

    [Fact]
    public void UC121_R2_a_posting_is_searched_by_its_trades_the_head_of_its_title_and_its_town()
    {
        var words = CatalogSearchWords.Of("Comptable senior (H/F), agence", "Saint-Louis, Sénégal", ["2411", "3313"]);

        Assert.Equal(["trade:2411", "trade:3313", "word:comptable", "town:saint loui"], words);
        Assert.Equal(["word:chauffeur"], CatalogSearchWords.Of("Chauffeurs", "", []));
        Assert.Null(CatalogSearchWords.Town(" "));
    }

    [Theory]
    [InlineData("2027-01-15", "2026-10-01", "2027-01-15")]
    [InlineData("2027-07-09", null, "2027-07-09")]
    [InlineData("2099-12-31", null, "2027-07-09")]
    [InlineData(null, "2027-01-01", "2027-03-02")]
    [InlineData(null, null, "2027-02-09")]
    public void UC120_R10_a_posting_stays_until_its_deadline_else_sixty_days_else_thirty_days_after_we_first_read_it(
        string? deadline, string? postedOn, string until)
    {
        static DateOnly? Day(string? text) => text is null ? null : DateOnly.ParseExact(text, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(Day(until), PostingLifetime.VisibleUntil(Day(deadline), Day(postedOn), new DateOnly(2027, 1, 10)));
    }
}