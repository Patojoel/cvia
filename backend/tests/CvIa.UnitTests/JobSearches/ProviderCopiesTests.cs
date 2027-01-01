using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;

namespace CvIa.UnitTests.JobSearches;

/// <summary>UC-121 R12 : une annonce du fournisseur déjà obtenue se reconnaît, même quand son lieu est mal écrit.</summary>
public sealed class ProviderCopiesTests
{
    [Fact]
    public void UC121_R12_a_posting_of_a_country_has_the_print_of_our_base() =>
        Assert.Equal([PostingFingerprint.Of("CM", "Comptable", "Sawa", "Douala", "")], JobPostings.Fingerprints(Posting("Douala"), "CM"));

    [Theory]
    [InlineData("Douala, Cameroun", "CM", 1)]
    [InlineData("Montréal, QC", "CA", 5)]
    [InlineData("Douala", "CM", 5)]
    public void UC121_R12_searched_everywhere_it_has_the_print_of_each_country_it_may_be_in(string location, string country, int prints)
    {
        var found = JobPostings.Fingerprints(Posting(location), "");

        Assert.Equal(prints, found.Count);
        Assert.Contains(PostingFingerprint.Of(country, "Comptable", "Sawa", location, ""), found);
    }

    [Theory]
    [InlineData("Douala", "Cameroun", true)]
    [InlineData("", "", true)]
    [InlineData("Douala", "Yaoundé", false)]
    public void UC121_R12_the_same_job_without_its_town_is_a_copy(string one, string other, bool expected)
    {
        Assert.Equal(expected, IsCopy(Posting(one), Posting(other)));
        Assert.Equal(expected, IsCopy(Posting(other), Posting(one)));
    }

    [Fact]
    public void UC121_R12_another_employer_or_no_employer_is_not_a_copy()
    {
        Assert.False(IsCopy(Posting(""), Posting("", "Marché Plus")));
        Assert.False(IsCopy(Posting("", ""), Posting("", "")));
    }

    [Fact]
    public void UC121_R12_the_same_job_in_another_country_is_not_a_copy() =>
        Assert.DoesNotContain(
            Assert.Single(JobPostings.CopyMarks(Posting("Douala"), "CM")).Held,
            Assert.Single(JobPostings.CopyMarks(Posting(""), "CI")).Blocking);

    [Fact]
    public void UC121_R12_a_posting_of_our_base_carries_what_tells_a_copy()
    {
        var sheet = new JobOfferSheet("Comptable", "Sawa", "Douala", "", [], [], "", "", "fr", Deadline: null);
        var words = new CatalogPosting(
            "CM", "empreinte", IsRemote: false, IsResidentsOnly: false, PostedOn: null, new DateOnly(2027, 2, 1), sheet, "", null, null, null)
            .SearchWords([]);

        Assert.Contains(Assert.Single(JobPostings.CopyMarks(Posting("Cameroun"), "CM")).Held, words);
        Assert.DoesNotContain(Assert.Single(JobPostings.CopyMarks(Posting("Yaoundé"), "CM")).Held, words);
    }

    // Avoir l'une fait reconnaître l'autre.
    private static bool IsCopy(JobPosting held, JobPosting candidate) =>
        JobPostings.CopyMarks(candidate, "CM").Any(copy =>
            copy.Blocking.Intersect(JobPostings.CopyMarks(held, "CM").Select(mine => mine.Held)).Any());

    private static JobPosting Posting(string location, string company = "Sawa") =>
        AnOffer.Posting() with { Location = location, Company = company, Text = "" };
}