using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-108 : les liens professionnels du CV.</summary>
public sealed class CvLinkTests
{
    private static readonly CvDocument Cv = CvDocument.Empty with { Identity = new CvIdentity("Awa Ngono", "", "", "", "") };

    private static CvDocument With(params string[] urls) => Cv with { Links = urls.Select(url => new CvLink(url)).ToList() };

    [Fact]
    public void UC108_R1_a_ninth_link_is_refused()
    {
        var eight = Enumerable.Range(0, 8).Select(i => $"https://exemple.cm/{i}").ToArray();

        Assert.Equal(8, CvDocumentRules.Validate(With(eight)).Links.Count);
        Assert.Throws<CvDocumentInvalid>(() => CvDocumentRules.Validate(With([.. eight, "https://exemple.cm/9"])));
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("http://exemple.cm")]
    [InlineData("https://127.0.0.1/a")]
    [InlineData("https://localhost/a")]
    [InlineData("https://moi:secret@exemple.cm")]
    [InlineData("https://exemple.cm/\u0000x")]
    [InlineData("https://exemple.cm/\u202Egpj.exe")]
    [InlineData("https://exemple.cm/a\u200Bb")]
    [InlineData("exemple.cm/awa")]
    [InlineData("")]
    [InlineData(null)]
    public void UC108_R1_a_link_leads_to_a_real_https_site(string? url) =>
        Assert.Throws<CvDocumentInvalid>(() => CvDocumentRules.Validate(With(url!)));

    [Fact]
    public void UC108_R1_an_address_longer_than_300_characters_is_refused() =>
        Assert.Throws<CvDocumentInvalid>(() => CvDocumentRules.Validate(With("https://exemple.cm/" + new string('a', 290))));

    [Theory]
    [InlineData("https://github.com/awa", "https://github.com/awa/")]
    [InlineData("https://github.com/awa", "https://www.GitHub.com/Awa")]
    public void UC108_R1_the_same_address_written_twice_is_refused(string first, string second) =>
        Assert.Throws<CvDocumentInvalid>(() => CvDocumentRules.Validate(With(first, second)));

    [Theory]
    [InlineData("https://www.linkedin.com/in/awa-sall", "linkedin")]
    [InlineData("https://cm.linkedin.com/in/awa", "linkedin")]
    [InlineData("https://github.com/awa", "github")]
    [InlineData("https://gist.github.com/awa", "github")]
    [InlineData("https://awa.github.io", "website")]
    [InlineData("https://github.com.exemple.cm/awa", "website")]
    [InlineData("https://notgithub.com/awa", "website")]
    [InlineData("https://gitlab.com/awa", "gitlab")]
    [InlineData("https://www.behance.net/awa", "behance")]
    [InlineData("https://dribbble.com/awa", "dribbble")]
    [InlineData("https://youtu.be/abc", "youtube")]
    [InlineData("https://instagram.com/awa", "instagram")]
    [InlineData("https://facebook.com/awa", "facebook")]
    [InlineData("https://x.com/awa", "x")]
    [InlineData("https://twitter.com/awa", "x")]
    [InlineData("https://tiktok.com/@awa", "tiktok")]
    [InlineData("https://awa.exemple.cm", "website")]
    public void UC108_R2_the_site_is_read_from_the_address(string url, string site) => Assert.Equal(site, CvLinkSites.Of(url));

    [Theory]
    [InlineData("Merci de joindre votre GitHub", "github")]
    [InlineData("Profil GitHub apprécié", "github")]
    [InlineData("Lien vers votre portfolio", "portfolio")]
    [InlineData("Joindre votre book", "portfolio")]
    [InlineData("Envoyez un portfolio avec votre CV", "portfolio")]
    [InlineData("Portfolio obligatoire", "portfolio")]
    [InlineData("Please add your GitHub profile", "github")]
    [InlineData("GitHub profile required", "github")]
    [InlineData("Send a link to your portfolio", "portfolio")]
    [InlineData("Indiquez votre profil Linked In", "linkedin")]
    [InlineData("Vos profils GitHub et LinkedIn", "linkedin,github")]
    [InlineData("Joindre le lien de votre chaîne YouTube", "youtube")]
    [InlineData("Lien GitLab", "gitlab")]
    public void UC108_R5_an_offer_asks_for_a_profile_an_account_or_a_link(string text, string sites) =>
        Assert.Equal(sites.Split(','), CvLinkSites.AskedBy(text));

    [Theory]
    [InlineData("Maîtrise de GitLab CI et de Docker")]
    [InlineData("GitHub Actions")]
    [InlineData("Votre GitLab CI devra être maîtrisé")]
    [InlineData("Animer les pages Facebook et Instagram de nos clients")]
    [InlineData("Gestion du compte Facebook de l'entreprise")]
    [InlineData("Développer votre portefeuille et votre portfolio clients")]
    [InlineData("Tenue du livre de caisse (book keeping)")]
    [InlineData("Expérience en booking")]
    [InlineData("Publicité sur LinkedIn Ads")]
    [InlineData("")]
    public void UC108_R5_naming_a_tool_does_not_ask_for_a_link(string text) => Assert.Empty(CvLinkSites.AskedBy(text));

    [Theory]
    [InlineData("https://awa.exemple.cm", "portfolio", true)]
    [InlineData("https://behance.net/awa", "portfolio", true)]
    [InlineData("https://dribbble.com/awa", "portfolio", true)]
    [InlineData("https://linkedin.com/in/awa", "portfolio", false)]
    [InlineData("https://github.com/awa", "github", true)]
    [InlineData("https://gitlab.com/awa", "github", false)]
    public void UC108_R5_a_portfolio_is_a_personal_site_behance_or_dribbble(string url, string asked, bool answers) =>
        Assert.Equal(answers, CvLinkSites.Answers(url, asked));

    [Theory]
    [InlineData("https://www.linkedin.com/in/awa-sall/", "linkedin.com/in/awa-sall")]
    [InlineData("https://awa.exemple.cm/", "awa.exemple.cm")]
    public void UC108_R7_a_link_is_written_short(string url, string shown) => Assert.Equal(shown, CvLinks.Shown(url));
}