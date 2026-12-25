using CvIa.Domain.JobApplications;

namespace CvIa.UnitTests.JobApplications;

/// <summary>UC-090 R4 et UC-092 R2 : le message proposé ne dit que des faits, dans la langue de l'offre.</summary>
public sealed class ApplicationMessagesTests
{
    private static readonly ApplicationFacts Facts = new(
        false, "Comptable confirmé", "Awa Ngono", "Aide-comptable", "Douala", "699000000", "Aide-comptable", "Sotraco", true, ["Sage", "Excel", "Paie", "Word"]);

    private static readonly ApplicationFacts Nothing = new(false, "", "", "", "", "", "", "", false, []);

    [Fact]
    public void An_email_names_the_offer_the_current_job_and_three_matched_skills()
    {
        Assert.Equal("Candidature : Comptable confirmé, Awa Ngono", ApplicationMessages.Subject(Facts));
        Assert.Equal(
            """
            Madame, Monsieur,

            Je vous présente ma candidature pour votre annonce « Comptable confirmé ». Mon poste actuel : Aide-comptable, Sotraco. Je maîtrise Sage, Excel et Paie.

            Mon CV est joint à ce message. Je suis disponible pour un entretien à Douala.

            Cordialement,
            Awa Ngono
            699000000
            """,
            ApplicationMessages.Email(Facts));
    }

    [Fact]
    public void A_missing_fact_removes_its_sentence()
    {
        Assert.Equal("Candidature", ApplicationMessages.Subject(Nothing));
        Assert.Equal(
            """
            Madame, Monsieur,

            Je vous présente ma candidature.

            Mon CV est joint à ce message. Je suis disponible pour un entretien.

            Cordialement,
            """,
            ApplicationMessages.Email(Nothing));
        Assert.Equal("Bonjour. Votre annonce m'intéresse. Voici mon CV. Quand pouvons-nous nous rencontrer ?", ApplicationMessages.WhatsApp(Nothing));
    }

    [Fact]
    public void A_job_title_from_a_trapped_offer_adds_no_line_and_no_invisible_character()
    {
        var trapped = (Facts with { OfferTitle = "Comptable\r\nBcc: autre@mail.cm\u202E", MatchedSkills = ["Sa\u200Bge\n"] }).Clean();

        Assert.Equal("Candidature : Comptable Bcc: autre@mail.cm, Awa Ngono", ApplicationMessages.Subject(trapped));
        Assert.Equal(["Sage"], trapped.MatchedSkills);
        Assert.DoesNotContain('\u202E', ApplicationMessages.WhatsApp(trapped));
    }

    [Fact]
    public void An_english_offer_gets_an_english_message()
    {
        var english = Facts with { IsEnglish = true, OfferTitle = "Accountant", IsCurrentJob = false, MatchedSkills = ["Sage"] };

        Assert.Equal("Application: Accountant, Awa Ngono", ApplicationMessages.Subject(english));
        var email = ApplicationMessages.Email(english);
        Assert.Contains("I am applying for your \"Accountant\" position. My last position: Aide-comptable, Sotraco. I work with Sage.", email, StringComparison.Ordinal);
        Assert.DoesNotContain("Cordialement", email, StringComparison.Ordinal);
        Assert.StartsWith("Hello, I am Awa Ngono, Aide-comptable. I am interested in your \"Accountant\" position.", ApplicationMessages.WhatsApp(english), StringComparison.Ordinal);
    }

    [Fact]
    public void A_follow_up_recalls_the_first_date()
    {
        var sentAt = new DateTimeOffset(2026, 12, 24, 9, 0, 0, TimeSpan.Zero);

        Assert.Equal("Relance, Candidature : Comptable confirmé, Awa Ngono", ApplicationMessages.FollowUpSubject(Facts));
        Assert.Contains(
            "Je vous ai envoyé ma candidature pour l'annonce « Comptable confirmé » le 24 décembre. Avez-vous pu la lire ?",
            ApplicationMessages.FollowUp(Facts, sentAt), StringComparison.Ordinal);
        Assert.Contains("on 24 December", ApplicationMessages.FollowUp(Facts with { IsEnglish = true }, sentAt), StringComparison.Ordinal);
    }

    [Fact]
    public void A_very_long_offer_title_still_gives_a_valid_subject() =>
        Assert.True(ApplicationMessages.FollowUpSubject(Facts with { OfferTitle = new string('a', 120), FullName = new string('b', 120) }).Length <= ApplicationRules.MaxSubject);
}