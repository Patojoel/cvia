using CvIa.Application.Cv;
using CvIa.Application.JobOffers;
using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-108 R5 : les sites demandés, lus dans le texte brut de l'annonce.</summary>
public sealed class CvLinkAnnouncementTests
{
    private static readonly JobOfferSheet Sheet = new("Développeuse", "Acme", "Douala", "", ["Développer"], [], "", "", "fr", null);

    [Theory]
    [InlineData("Accueil\nMerci de joindre votre GitHub à la candidature.\nContact", "github")]
    [InlineData("Documents à fournir : CV, lettre, lien GitHub", "github")]
    [InlineData("Portfolio obligatoire.", "portfolio")]
    [InlineData("Please send your GitHub and LinkedIn profiles.", "linkedin,github")]
    [InlineData("Your Behance link is required", "behance")]
    [InlineData("Rejoignez-nous ! Envoyez votre CV et votre portfolio.", "portfolio")]
    [InlineData("Send your CV with your LinkedIn profile to jobs@acme.cm", "linkedin")]
    [InlineData("Please submit a resume along with your LinkedIn profile.", "linkedin")]
    [InlineData("Envoyez votre CV avec votre profil LinkedIn", "linkedin")]
    [InlineData("Merci d'envoyer un CV à jour avec votre profil LinkedIn.", "linkedin")]
    public void UC108_R5_a_request_in_the_raw_text_is_detected(string text, string sites) =>
        Assert.Equal(sites.Split(','), CvLinkSites.AskedByAnnouncement(text));

    [Theory]
    [InlineData("Suivez-nous sur LinkedIn")]
    [InlineData("Merci de votre visite, suivez-nous sur notre page Facebook")]
    [InlineData("Follow us on LinkedIn and send your feedback")]
    [InlineData("Partager sur Facebook")]
    [InlineData("Share on LinkedIn")]
    [InlineData("Send to Facebook")]
    [InlineData("Envoyer par Facebook à un ami votre candidature")]
    [InlineData("Votre profil LinkedIn")]
    [InlineData("Your LinkedIn profile")]
    [InlineData("Se connecter avec votre compte LinkedIn pour postuler")]
    [InlineData("Sign in with your LinkedIn account to apply")]
    [InlineData("Postuler avec votre profil LinkedIn")]
    [InlineData("Apply with your LinkedIn profile")]
    [InlineData("Submit your application with your LinkedIn profile")]
    [InlineData("Envoyez votre CV ou connectez-vous avec votre profil LinkedIn")]
    [InlineData("Send your CV with LinkedIn")]
    [InlineData("Importez votre CV ou votre profil LinkedIn")]
    [InlineData("Créez votre CV à partir de votre profil LinkedIn")]
    [InlineData("Retrouvez-nous sur LinkedIn | Envoyer")]
    [InlineData("Accueil • Votre compte Facebook • Postuler")]
    public void UC108_R5_the_menus_and_buttons_of_a_page_ask_for_nothing(string text) =>
        Assert.Empty(CvLinkSites.AskedByAnnouncement(text));

    [Fact]
    public void UC108_a_text_built_to_slow_the_detection_finds_nothing_and_does_not_fail()
    {
        var linking = "votre " + string.Concat(Enumerable.Repeat("de la le les vos et ou ", 20_000));
        var spaces = string.Concat(Enumerable.Repeat("apply votre" + new string(' ', 500), 2_000));
        var dotted = "votre cv " + string.Concat(Enumerable.Repeat("a.", 100_000)) + "1";

        foreach (var text in new[] { linking, spaces, dotted })
        {
            Assert.Empty(CvLinkSites.AskedBy(text));
            Assert.Empty(CvLinkSites.AskedByAnnouncement(text));
            Assert.Empty(CvLinks.FoundIn(text));
        }
    }

    [Fact]
    public void UC108_only_the_beginning_of_a_very_long_text_is_examined()
    {
        var far = new string('x', 60_000) + "\nMerci de joindre votre GitHub https://github.com/awa";

        Assert.Empty(CvLinkSites.AskedByAnnouncement(far));
        Assert.Empty(CvLinks.FoundIn(far));
    }

    [Fact]
    public void UC108_R5_the_sheet_keeps_what_the_announcement_asked_and_a_correction_does_not_erase_it()
    {
        var offer = JobOffer.Submit(Guid.CreateVersion7(), Guid.CreateVersion7(), JobOfferSource.Text, Guid.CreateVersion7(), DateTimeOffset.UnixEpoch);
        offer.Fill(Sheet with { AskedSites = ["github"] });

        offer.Correct(Sheet with { Title = "Développeuse senior" });

        Assert.Equal(["github"], offer.Sheet!.AskedSites);
    }

    [Fact]
    public void UC108_R5_the_asked_sites_are_stored_only_when_there_are_some()
    {
        Assert.DoesNotContain("askedSites", JobOfferSheetJson.Serialize(Sheet), StringComparison.Ordinal);
        Assert.Equal(["github"], JobOfferSheetJson.Deserialize(JobOfferSheetJson.Serialize(Sheet with { AskedSites = ["github"] })).AskedSites);
    }

    [Fact]
    public void UC108_a_stored_value_that_is_not_a_known_site_is_ignored()
    {
        var json = JobOfferSheetJson.Serialize(Sheet)[..^1] + ",\"askedSites\":[\"myspace\",\"github\",\"github\",null]}";

        Assert.Equal(["github"], JobOfferSheetJson.Deserialize(json).AskedSites);
    }

    [Fact]
    public void UC108_the_asked_sites_make_no_score_stale() =>
        Assert.Equal(
            CvSourceHash.OfComparison(Sheet, CvDocument.Empty),
            CvSourceHash.OfComparison(Sheet with { AskedSites = ["github"] }, CvDocument.Empty));

    [Fact]
    public void UC108_R5_the_sheet_is_examined_once_when_it_is_written()
    {
        var offer = JobOffer.Submit(Guid.CreateVersion7(), Guid.CreateVersion7(), JobOfferSource.Text, Guid.CreateVersion7(), DateTimeOffset.UnixEpoch);

        offer.Fill(Sheet with { Skills = ["Votre profil LinkedIn"], AskedSites = ["github"] });
        Assert.Equal(["linkedin", "github"], offer.Sheet!.AskedSites);

        offer.Correct(Sheet with { Missions = ["Joindre votre portfolio"] });
        Assert.Equal(["linkedin", "github", "portfolio"], offer.Sheet!.AskedSites);
    }

    [Fact]
    public void UC108_a_text_cut_in_the_middle_of_an_emoji_is_still_read()
    {
        const char halfOfAnEmoji = '\ud83d';

        Assert.Equal(["github"], CvLinkSites.AskedByAnnouncement("Merci de joindre votre GitHub. Bravo " + halfOfAnEmoji));
    }
}