using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-120 R5 : une date est calculée par le code, ou reste vide.</summary>
public sealed class PostingDatesTests
{
    private static readonly DateOnly Today = new(2026, 12, 31);

    [Theory]
    [InlineData("2027-01-15T10:00:00Z", "fr", "2027-01-15")]
    [InlineData("03/04/2027", "fr", "2027-04-03")]
    [InlineData("25/04/2027", "en", "2027-04-25")]
    [InlineData("04/25/2027", "en", "2027-04-25")]
    [InlineData("1er février 2027", "fr", "2027-02-01")]
    [InlineData("March 3, 2027", "en", "2027-03-03")]
    [InlineData("Publié aujourd'hui", "fr", "2026-12-31")]
    [InlineData("hier", "fr", "2026-12-30")]
    [InlineData("il y a 3 jours", "fr", "2026-12-28")]
    [InlineData("il y a une semaine", "fr", "2026-12-24")]
    [InlineData("2 months ago", "en", "2026-10-31")]
    [InlineData("il y a 5 heures", "fr", "2026-12-31")]
    [InlineData("٢٠٢٦-١٢-٢٠", "fr", "2026-12-20")]
    public void UC120_R5_a_clear_date_is_read(string extract, string language, string expected) =>
        Assert.Equal(DateOnly.ParseExact(expected, "yyyy-MM-dd", null), PostingDates.Read(extract, Today, language));

    [Theory]
    [InlineData("03/04/2027", "en")]
    [InlineData("30+ days ago", "en")]
    [InlineData("31 février 2027", "fr")]
    [InlineData("bientôt", "fr")]
    [InlineData("15 janvier", "fr")]
    [InlineData("", "fr")]
    [InlineData("99999999999 jours", "fr")]
    public void UC120_R5_a_doubtful_date_stays_empty(string extract, string language) =>
        Assert.Null(PostingDates.Read(extract, Today, language));
}