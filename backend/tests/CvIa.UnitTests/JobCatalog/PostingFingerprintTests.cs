using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-120 R9 : la même annonce, où qu'elle soit publiée.</summary>
public sealed class PostingFingerprintTests
{
    [Fact]
    public void UC120_R9_the_same_post_employer_and_town_on_three_sites_is_one_posting()
    {
        var first = Of("Comptable", "Sawa Transit", "Douala", "Texte du premier site.");

        Assert.Matches("^[0-9a-f]{64}$", first);
        Assert.Equal(first, Of("COMPTABLE (H/F)", "SAWA  Transit", "Douala, Littoral, Cameroun", "Un autre texte, plus long."));
        Assert.Equal(first, Of("Comptables", "Sawa-Transit", "Douala (Cameroun)", ""));
    }

    [Theory]
    [InlineData("Comptable", "Marché Plus", "Yaoundé")]
    [InlineData("Comptable", "Autre Employeur", "Douala")]
    [InlineData("Caissier", "Marché Plus", "Douala")]
    [InlineData("Comptable senior", "Marché Plus", "Douala")]
    public void UC120_R9_another_town_employer_or_post_is_another_posting(string title, string company, string town)
    {
        Assert.NotEqual(Of("Comptable", "Marché Plus", "Douala", "Texte"), Of(title, company, town, "Texte"));
    }

    [Fact]
    public void UC120_R9_without_employer_the_whole_text_must_be_the_same()
    {
        var start = string.Join(' ', Enumerable.Repeat("mot", 50));
        var first = Of("Comptable", "", "Douala", start + " lundi");

        Assert.Equal(first, Of("Comptable", " ", "Douala", start.ToUpperInvariant() + ", lundi."));
        Assert.NotEqual(first, Of("Comptable", "", "Douala", start + " mardi"));
        Assert.NotEqual(first, Of("Comptable", "", "Yaoundé", start + " lundi"));
    }

    [Theory]
    [InlineData("Sawa")]
    [InlineData("")]
    public void UC120_R9_the_same_post_in_another_country_is_another_posting(string company) =>
        Assert.NotEqual(
            PostingFingerprint.Of("CM", "Comptable", company, "Douala", "Texte"),
            PostingFingerprint.Of("CA", "Comptable", company, "Douala", "Texte"));

    [Theory]
    [InlineData("Douala", true)]
    [InlineData("Douala, Cameroun", true)]
    [InlineData("Montréal, QC", true)]
    [InlineData("Cameroun", false)]
    [InlineData("Remote (Africa)", false)]
    [InlineData("Télétravail", false)]
    [InlineData("", false)]
    public void UC120_R9_a_country_or_remote_work_is_not_a_town(string location, bool expected) =>
        Assert.Equal(expected, PostingFingerprint.SaysTown(location));

    [Fact]
    public void UC120_R9_a_field_cannot_pass_for_its_neighbour()
    {
        Assert.NotEqual(Of("Chef de", "parc", "Douala", ""), Of("Chef", "de parc", "Douala", ""));
    }

    [Theory]
    [InlineData("Recrutement d'un comptable")]
    [InlineData("Nous recrutons des comptables")]
    public void UC120_R9_the_lead_in_of_a_title_does_not_make_another_posting(string title) =>
        Assert.Equal(Of("Comptable", "Sawa", "Douala", ""), Of(title, "Sawa", "Douala", ""));

    [Fact]
    public void UC120_R9_two_titles_made_of_a_lead_in_alone_stay_apart() =>
        Assert.NotEqual(Of("Nous recrutons", "Sawa", "Douala", ""), Of("Avis de recrutement", "Sawa", "Douala", ""));

    private static string Of(string title, string company, string town, string text) => PostingFingerprint.Of("CM", title, company, town, text);
}