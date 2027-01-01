using CvIa.Domain.JobCatalog;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-119 R6 et R7 : ce que robots.txt permet (RFC 9309).</summary>
public sealed class RobotsRulesTests
{
    private static bool Allows(string robots, string path) =>
        RobotsRules.Parse(robots, "CvIaJobReader").Allows(new Uri("https://a.exemple.test" + path));

    [Theory]
    [InlineData("/offres", false)]
    [InlineData("/offres/12", false)]
    [InlineData("/contact", true)]
    [InlineData("/Offres", true)]
    public void UC119_R7_a_forbidden_path_is_not_read(string path, bool isAllowed) =>
        Assert.Equal(isAllowed, Allows("User-agent: *\nDisallow: /offres", path));

    [Theory]
    [InlineData("User-agent: *\nDisallow: /\n\nUser-agent: cviajobreader\nDisallow: /prive", "/offres", true)]
    [InlineData("User-agent: *\nDisallow:\n\nUser-agent: CvIaJobReader/1.0\nDisallow: /", "/offres", false)]
    [InlineData("User-agent: Googlebot\nDisallow: /", "/offres", true)]
    [InlineData("User-agent: Googlebot\nUser-agent: CvIaJobReader\nDisallow: /offres", "/offres", false)]
    [InlineData("User-agent: CvIaJobReader\nAllow: /a\n\nUser-agent: CvIaJobReader\nDisallow: /b", "/b", false)]
    public void UC119_R6_our_name_wins_over_the_group_for_everyone(string robots, string path, bool isAllowed) =>
        Assert.Equal(isAllowed, Allows(robots, path));

    [Theory]
    [InlineData("Disallow: /offres\nAllow: /offres/publiques", "/offres/publiques/1", true)]
    [InlineData("Allow: /offres\nDisallow: /offres/privees", "/offres/privees/1", false)]
    [InlineData("Disallow: /offres\nAllow: /offres", "/offres", true)]
    public void UC119_R6_the_longest_rule_wins_and_allow_wins_a_tie(string rules, string path, bool isAllowed) =>
        Assert.Equal(isAllowed, Allows("User-agent: *\n" + rules, path));

    [Theory]
    [InlineData("/*/admin", "/fr/admin/x", false)]
    [InlineData("/*?page=", "/offres?page=2", false)]
    [InlineData("/*?page=", "/offres", true)]
    [InlineData("/*.php$", "/liste.php", false)]
    [InlineData("/*.php$", "/liste.php?x=1", true)]
    [InlineData("/offres$", "/offres", false)]
    [InlineData("/offres$", "/offres/1", true)]
    [InlineData("/a*a$", "/a", true)]
    [InlineData("/m%C3%A9tiers", "/métiers", false)]
    [InlineData("/métiers", "/m%c3%a9tiers", false)]
    [InlineData("/%7Ejobs", "/~jobs", false)]
    public void UC119_R6_stars_dollars_and_encoded_letters_are_understood(string rule, string path, bool isAllowed) =>
        Assert.Equal(isAllowed, Allows($"User-agent: *\nDisallow: {rule}", path));

    [Theory]
    [InlineData("User-agent: *\nCrawl-delay: 10\nDisallow: /x", 10)]
    [InlineData("User-agent: *\nCrawl-delay: 0.5", 1)]
    [InlineData("User-agent: *\nCrawl-delay: 9999999999", 86400)]
    [InlineData("User-agent: *\nCrawl-delay: vite", null)]
    [InlineData("User-agent: *\nCrawl-delay: -3", null)]
    [InlineData("User-agent: *\nCrawl-delay: 20\n\nUser-agent: CvIaJobReader\nCrawl-delay: 3", 3)]
    [InlineData("Crawl-delay: 20", null)]
    public void UC119_R6_the_delay_the_site_asks_for_is_kept(string robots, int? seconds) =>
        Assert.Equal(seconds, RobotsRules.Parse(robots, "CvIaJobReader").DelaySeconds);

    [Fact]
    public void UC119_R6_comments_windows_lines_and_other_keys_are_ignored()
    {
        const string robots = "﻿# tout\r\nUSER-AGENT : * # nous aussi\r\nSitemap: https://a.exemple.test/s.xml\r\nDisallow: /offres # non\r\n";

        Assert.False(Allows(robots, "/offres"));
    }

    [Fact]
    public void UC119_R6_a_hostile_file_is_judged_without_delay()
    {
        var rule = "Disallow: /" + string.Concat(Enumerable.Repeat("*a", 200_000)) + "b";

        Assert.True(Allows("User-agent: *\n" + rule, "/" + new string('a', 2_000)));
    }

    [Theory]
    [InlineData(RobotsAnswer.Found, "User-agent: *\nDisallow: /offres", "forbidden", null)]
    [InlineData(RobotsAnswer.Found, "User-agent: *\nCrawl-delay: 7\nDisallow: /x", "allowed", 7)]
    [InlineData(RobotsAnswer.Missing, "", "allowed", null)]
    [InlineData(RobotsAnswer.Refused, "", "forbidden", null)]
    [InlineData(RobotsAnswer.Silent, "", "unreachable", null)]
    public void UC119_R6_R7_the_answer_of_the_site_gives_the_verdict(RobotsAnswer answer, string content, string verdict, int? delay)
    {
        var check = RobotsCheck.Of(new RobotsFile(answer, content), new Uri("https://a.exemple.test/offres"));

        Assert.Equal(new RobotsCheck(verdict, delay), check);
    }

    [Fact]
    public void UC119_R6_the_cut_last_line_of_a_file_too_long_is_not_read()
    {
        var file = new RobotsFile(RobotsAnswer.Found, "User-agent: *\nDisallow: /prive\nDisallow: /", IsTruncated: true);

        Assert.Equal("allowed", RobotsCheck.Of(file, new Uri("https://a.exemple.test/offres")).Verdict);
    }
}