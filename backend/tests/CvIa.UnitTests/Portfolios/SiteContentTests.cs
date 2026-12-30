using CvIa.Domain.Cv;
using CvIa.Domain.Portfolios;

namespace CvIa.UnitTests.Portfolios;

/// <summary>UC-109 R3 à R5, UC-110 R6 : ce qu'un visiteur reçoit du CV.</summary>
public sealed class SiteContentTests
{
    private static readonly CvDocument Cv = CvDocument.Empty with
    {
        Identity = new CvIdentity("Awa Ngono", "Aide-comptable", "Douala", "699112233", "awa@exemple.test", "1998-04-12", "Camerounaise", "single"),
        Summary = "Aide-comptable depuis 2021.",
        Experiences = [new CvExperience("Aide-comptable", "Sotraco", "Douala", "2021-01", "", ["Saisie des factures"])],
        Educations = [new CvEducation("BTS", "IUT", "Douala", "2020")],
        Skills = ["Sage"],
        Links = [new CvLink("https://linkedin.com/in/awa", OnCv: false), new CvLink("https://awa.exemple.test/")],
    };

    [Fact]
    public void UC109_R4_the_path_skills_links_and_contact_come_from_the_cv()
    {
        var shown = Show([], showsPhone: true);

        Assert.Equal(new SiteIdentity("Awa Ngono", "Aide-comptable", "Douala", "699112233", "awa@exemple.test"), shown.Identity);
        Assert.Equal(new SiteExperience("Aide-comptable", "Sotraco", "Douala", "2021-01", ""), Assert.Single(shown.Experiences));
        Assert.Equal(new SiteEducation("BTS", "IUT", "Douala", "2020"), Assert.Single(shown.Educations));
        Assert.Equal(["Sage"], shown.Skills);
        Assert.Equal(
            [new SiteLink("https://linkedin.com/in/awa", "linkedin"), new SiteLink("https://awa.exemple.test/", "website")], shown.Links);
    }

    [Fact]
    public void UC110_R6_the_phone_is_absent_until_chosen() => Assert.Equal("", Show([], showsPhone: false).Identity.Phone);

    [Theory]
    [InlineData("about", 0, 1, 1, 1, 2)]
    [InlineData("path", 1, 0, 0, 1, 2)]
    [InlineData("skills", 1, 1, 1, 0, 2)]
    [InlineData("links", 1, 1, 1, 1, 0)]
    public void UC109_R3_a_hidden_section_is_not_sent(string hidden, int intro, int experiences, int educations, int skills, int links)
    {
        var shown = Show([hidden], showsPhone: false);

        Assert.Equal(
            (intro, experiences, educations, skills, links),
            (shown.Intro.Length > 0 ? 1 : 0, shown.Experiences.Count, shown.Educations.Count, shown.Skills.Count, shown.Links.Count));
    }

    [Fact]
    public void UC109_R5_empty_texts_fall_back_on_the_cv()
    {
        var empty = Show([], showsPhone: false);
        var written = SiteContent.Of(Cv, new SiteChoices([], "Des comptes justes", "Je tiens vos comptes.", ShowsPhone: false));

        Assert.Equal(("Aide-comptable", "Aide-comptable depuis 2021."), (empty.Headline, empty.Intro));
        Assert.Equal(("Des comptes justes", "Je tiens vos comptes."), (written.Headline, written.Intro));
    }

    private static SiteContent Show(IReadOnlyList<string> hidden, bool showsPhone) => SiteContent.Of(Cv, new SiteChoices(hidden, "", "", showsPhone));
}