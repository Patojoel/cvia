using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.JobApplications;

namespace CvIa.UnitTests.JobApplications;

/// <summary>UC-098 : ce qu'on garde d'un message écrit par l'assistant. Faits fictifs.</summary>
public sealed class WrittenMessageTests
{
    private static readonly ApplicationFacts Awa =
        new(false, "Comptable", "Awa Ngono", "Aide-comptable", "Douala", "+237699000000", "Aide-comptable", "Société Exemple", true, []);

    private static readonly WrittenMessageFacts Facts = new(
        "Awa Ngono\nDouala\nAide-comptable Société Exemple 2021\nBTS Comptabilité\nSaisie sur Sage",
        new OfferMention("Comptable", "Groupe Exemple", "Yaoundé", ["Sage", "SAP", "fiscalité"]),
        Awa);

    private const string Body = """
        Madame, Monsieur,

        Je postule au poste de Comptable chez Groupe Exemple. Depuis 2021, je tiens les comptes de la Société Exemple sur Sage, de la saisie au rapprochement.

        Je suis disponible pour un entretien à Yaoundé.
        """;

    [Fact]
    public void UC098_R3_an_email_gets_its_subject_and_its_signature()
    {
        var message = WrittenMessageRules.Check(ApplicationChannel.Email, "Comptable, Awa Ngono", Body, Facts);

        Assert.Equal("Comptable, Awa Ngono", message.Subject);
        Assert.StartsWith("Madame, Monsieur,\n\nJe postule", message.Body, StringComparison.Ordinal);
        Assert.EndsWith("Cordialement,\nAwa Ngono\n+237699000000", message.Body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Comptable avec 12 ans de métier")]
    public void UC098_R3_an_unusable_subject_is_replaced(string subject) =>
        Assert.Equal("Candidature : Comptable, Awa Ngono", WrittenMessageRules.Check(ApplicationChannel.Email, subject, Body, Facts).Subject);

    [Fact]
    public void UC098_a_whatsapp_message_has_no_subject_and_no_signature()
    {
        var message = WrittenMessageRules.Check(
            ApplicationChannel.WhatsApp, "ignoré", "Bonjour, je suis Awa Ngono. Votre poste de Comptable m'intéresse. Quand pouvons-nous nous rencontrer ?", Facts);

        Assert.Equal("", message.Subject);
        Assert.EndsWith("nous rencontrer ?", message.Body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("J'ai 8 ans d'expérience.")]
    [InlineData("J'ai huit ans d'expérience.")]
    [InlineData("J'ai travaillé chez Orange.")]
    [InlineData("Je maîtrise SAP depuis mon premier poste.")]
    [InlineData("Je maîtrise aussi la fiscalité.")]
    [InlineData("Je suis titulaire d'un master en finance.")]
    [InlineData("Harvard m'a remis un doctorat.")]
    [InlineData("Répondez-moi au 677445566.")]
    [InlineData("Répondez-moi au ６７７４４５５６６.")]
    [InlineData("Mon profil : piege．com/awa")]
    [InlineData("Mon profil : piege[.]com")]
    [InlineData("Mon profil : piege point com")]
    [InlineData("Mon adresse : moi＠piege")]
    [InlineData("Mon profil : https://exemple.test/awa")]
    [InlineData("Écrivez à awa@exemple.test")]
    public void UC098_R2_an_invention_or_a_link_refuses_the_message(string added) =>
        Assert.Throws<AiOutputRejected>(() => WrittenMessageRules.Check(ApplicationChannel.Email, "", $"{Body}\n\n{added}", Facts));

    /// <summary>Le titre est écrit par l'auteur de l'annonce : ni lien, ni numéro ne passe dans l'objet que le candidat envoie.</summary>
    [Theory]
    [InlineData("Comptable (WhatsApp 677445566)")]
    [InlineData("Comptable, postulez sur bit.ly/piege")]
    [InlineData("Comptable, écrire à rh@piege.test")]
    public void UC098_R2_a_trapped_title_loses_its_link_and_its_number(string title)
    {
        var facts = (Awa with { OfferTitle = title }).Clean();

        Assert.StartsWith("Comptable", facts.OfferTitle, StringComparison.Ordinal);
        Assert.DoesNotContain("677", ApplicationMessages.Subject(facts), StringComparison.Ordinal);
        Assert.DoesNotContain("piege", ApplicationMessages.Subject(facts), StringComparison.Ordinal);
        Assert.Throws<AiOutputRejected>(() => WrittenMessageRules.Check(
            ApplicationChannel.Email, "", $"{Body}\n\nRépondez-moi au 677445566.", Facts with { Offer = Facts.Offer with { Title = title } }));
    }

    [Fact]
    public void UC098_a_title_with_a_number_can_be_quoted_but_proves_nothing()
    {
        var facts = Facts with { Offer = Facts.Offer with { Title = "Comptable, 5 ans d'expérience" } };

        Assert.NotNull(WrittenMessageRules.Check(
            ApplicationChannel.Email, "", Body.Replace("poste de Comptable", "poste « Comptable, 5 ans d'expérience »", StringComparison.Ordinal), facts));
        Assert.Throws<AiOutputRejected>(() => WrittenMessageRules.Check(ApplicationChannel.Email, "", $"{Body}\n\nJ'ai 5 ans d'expérience.", facts));
    }

    [Fact]
    public void UC098_a_message_too_short_or_too_long_is_refused()
    {
        Assert.Throws<AiOutputRejected>(() => WrittenMessageRules.Check(ApplicationChannel.Email, "", "Bonjour.", Facts));
        Assert.Throws<AiOutputRejected>(() => WrittenMessageRules.Check(ApplicationChannel.WhatsApp, "", new string('a', 701), Facts));
    }
}