using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-119 R6 : une adresse écrite autrement ne contourne pas un refus.</summary>
public sealed class RobotsRulesPathTests
{
    private static readonly RobotsRules Rules = RobotsRules.Parse("User-agent: *\nDisallow: /prive", RobotsCheck.Agent);

    [Theory]
    [InlineData("//prive/l")]
    [InlineData("/\\prive/l")]
    [InlineData("/%2Fprive/l")]
    [InlineData("/%2fprive/l")]
    [InlineData("/x%2F..%2Fprive/l")]
    [InlineData("/x%5C..%5Cprive/l")]
    public void UC119_R6_a_disguised_path_stays_forbidden(string path) =>
        Assert.False(Rules.Allows(new Uri($"https://a.exemple.test{path}")));

    [Theory]
    [InlineData("/offres/a%2Fb")]
    [InlineData("/offres?retour=%2Fprive")]
    public void UC119_R6_an_allowed_path_stays_allowed(string path) =>
        Assert.True(Rules.Allows(new Uri($"https://a.exemple.test{path}")));

    [Theory]
    [InlineData("User-agent: *\nDisallow: /prive", "unreachable")]
    [InlineData("User-agent: *\rDisallow: /offres\rCrawl-de", "forbidden")]
    public void UC119_R6_a_file_cut_without_a_whole_line_says_nothing(string cut, string verdict)
    {
        var file = new RobotsFile(RobotsAnswer.Found, verdict == "unreachable" ? "User-agent: * Disallow: /pri" : cut, IsTruncated: true);

        Assert.Equal(verdict, RobotsCheck.Of(file, new Uri("https://a.exemple.test/offres")).Verdict);
    }
}