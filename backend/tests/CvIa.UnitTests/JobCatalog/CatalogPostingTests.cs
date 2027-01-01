using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-120 R5 et R15 : ce que notre base garde d'une annonce, sans rien inventer.</summary>
public sealed class CatalogPostingTests
{
    [Theory]
    [InlineData("Nous cherchons un comptable pour la société : vous tenez les livres et la caisse de l'agence.", "en", "fr")]
    [InlineData("We are looking for an accountant to join our team and report to the director of finance.", "fr", "en")]
    [InlineData("Comptable, Sawa Transit, Douala", "en", "en")]
    [InlineData("Comptable, Sawa Transit, Douala", null, "fr")]
    [InlineData("Comptable, Sawa Transit, Douala", "sw", "fr")]
    public void UC120_R4_the_language_is_read_in_the_text_before_what_the_site_says(string text, string? said, string language) =>
        Assert.Equal(language, PostingLanguage.Of(text, said));

    private const string Page = "Comptable\nSawa Transit\nDouala\nTenir la caisse\nÉcrivez à rh@sawa.cm ou au +237 699 00 11 22";

    private static readonly DateOnly Seen = new(2027, 1, 10);

    private static CatalogReading Reading(string title = "Comptable", string salary = "") => new(
        "https://a.exemple.test/job/1", title, "Sawa Transit", "Douala", "", salary, null, null, false, false, [], [], true, true);

    private static CatalogPosting From(CatalogReading reading, PostingDraft draft, string page = Page) =>
        CatalogPosting.From(reading, draft, page, "CM", Seen);

    [Fact]
    public void UC120_R15_the_contact_written_in_the_posting_is_kept_apart_and_left_out_of_the_text()
    {
        var posting = From(Reading(), new PostingDraft(Email: "RH@sawa.cm", Phone: "+237 699 00 11 22"));

        Assert.Equal(("rh@sawa.cm", "+237699001122"), (posting.Email, posting.Phone));
        Assert.DoesNotContain("sawa.cm", posting.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("699", posting.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("699", string.Join(' ', posting.Sheet.Missions), StringComparison.Ordinal);
        Assert.Null(posting.Sheet.Contact);
    }

    [Fact]
    public void UC120_R15_a_contact_that_is_not_written_is_not_kept()
    {
        var posting = From(Reading(), new PostingDraft(Email: "invente@sawa.cm", Phone: "+237 611 11 11 11"));

        Assert.Equal(((string?)null, (string?)null), (posting.Email, posting.Phone));
    }

    [Fact]
    public void UC120_R5_a_posting_without_salary_or_date_keeps_them_empty_and_its_lines_stand_for_missions()
    {
        var posting = From(Reading(), new PostingDraft());

        Assert.Equal(((string?)null, (DateOnly?)null, new DateOnly(2027, 2, 9)), (posting.Salary, posting.PostedOn, posting.VisibleUntil));
        Assert.Contains("Tenir la caisse", posting.Sheet.Missions);
        Assert.Equal(PostingFingerprint.Of("CM", "Comptable", "Sawa Transit", "Douala", posting.Body), posting.Fingerprint);
    }

    [Fact]
    public void A_long_title_fits_the_offer_sheet() =>
        Assert.Equal(120, From(Reading(title: new string('a', 180)), new PostingDraft()).Sheet.Title.Length);

    [Theory]
    [InlineData("US", "CA", true)]
    [InlineData("ca", "CA", false)]
    [InlineData("Cameroon", "CA", true)]
    [InlineData("Ontario", "CA", false)]
    [InlineData(null, "CA", false)]
    public void UC120_R5_a_posting_that_says_another_country_is_abroad(string? written, string source, bool isAbroad) =>
        Assert.Equal(isAbroad, CatalogPosting.IsAbroad(new PostingDraft(Country: written), source));

    [Theory]
    [InlineData("Offre publiée le 3 janvier 2027", true)]
    [InlineData("Postulez avant le 15/01/2027", true)]
    [InlineData("il y a 3 jours", true)]
    [InlineData("Urgent, comptable à Douala, 2 ans d'expérience", false)]
    public void UC120_R12_a_page_says_whether_it_writes_any_date(string text, bool hasDate) =>
        Assert.Equal(hasDate, PostingDates.Appears(text, Seen));
}