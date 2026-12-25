using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-062 : tons (R3), contrôle de la lettre écrite (R1), retouche à la main (R7), versions (R8).</summary>
public sealed class CoverLetterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);

    private const string Facts = "Aide-comptable Sotraco 2021-01\nSaisie de 300 factures par mois\nSage\nExcel";

    private static readonly OfferMention Offer = new("Comptable", "Groupe Exemple", "Douala", ["Sage", "Fiscalité"]);

    private static string Letter(string middle = "J'ai saisi 300 factures par mois chez Sotraco.") =>
        "Madame, Monsieur,\n\nJe vous propose ma candidature au poste de comptable. Votre offre correspond à ce que je fais chaque jour.\n\n"
        + middle + "\n\n\n\nVeuillez agréer, Madame, Monsieur, mes salutations distinguées.";

    [Fact]
    public void UC062_R3_accepts_the_three_tones_and_refuses_any_other()
    {
        Assert.Equal("administrative", CoverLetterRules.Tone("administrative"));
        Assert.Throws<CoverLetterToneInvalid>(() => CoverLetterRules.Tone("funny"));
    }

    [Fact]
    public void UC062_R1_keeps_a_letter_whose_numbers_come_from_the_cv_and_tidies_its_paragraphs()
    {
        var body = CoverLetterRules.Check(Letter(), Facts, OfferMention.None);

        Assert.DoesNotContain("\n\n\n", body, StringComparison.Ordinal);
        Assert.Contains("300 factures", body, StringComparison.Ordinal);
    }

    [Fact]
    public void UC062_R1_refuses_a_letter_that_invents_a_number()
    {
        Assert.Throws<AiOutputRejected>(() => CoverLetterRules.Check(Letter("J'ai encadré 12 personnes."), Facts, OfferMention.None));
    }

    [Fact]
    public void UC062_R1_refuses_the_experience_the_offer_asks_for_when_the_cv_does_not_have_it()
    {
        // L'offre demande « 5 ans » : ce n'est pas un fait du candidat.
        Assert.Throws<AiOutputRejected>(() => CoverLetterRules.Check(Letter("Fort de mes 5 ans d'expérience sur Sage."), Facts, Offer));
    }

    [Fact]
    public void UC062_R1_refuses_a_school_or_an_employer_absent_from_the_cv_and_the_offer()
    {
        Assert.Throws<AiOutputRejected>(() => CoverLetterRules.Check(Letter("Je suis diplômée de HEC, comme Sotraco le sait."), Facts, Offer));
    }

    [Fact]
    public void UC062_R1_accepts_names_from_the_cv_and_the_offer_and_the_courtesy_formulas()
    {
        var body = CoverLetterRules.Check(
            Letter("Chez Sotraco, j'utilise Sage et Excel ; vos missions à Douala, Monsieur le Directeur, me motivent."),
            Facts,
            Offer);

        Assert.Contains("Douala", body, StringComparison.Ordinal);
    }

    /// <summary>L'annonce demande SAP, un master et 5 ans : une lettre qui les attribue au candidat est refusée.</summary>
    [Theory]
    [InlineData("Je maîtrise SAP depuis mon premier poste.")]
    [InlineData("Je maîtrise la fiscalité et ses déclarations.")]
    [InlineData("Je suis titulaire d'un master en finance.")]
    [InlineData("J'ai huit ans d'expérience dans ce métier.")]
    [InlineData("J'ai 5 ans d'expérience dans ce métier.")]
    [InlineData("Répondez-moi au 677 44 55 66.")]
    [InlineData("Mon profil complet est sur piege point com.")]
    public void UC062_R1_the_offer_never_lends_its_demands_to_the_candidate(string claim) =>
        Assert.Throws<AiOutputRejected>(() => CoverLetterRules.Check(
            Letter(claim), Facts, new OfferMention("Comptable, 5 ans d'expérience", "Groupe Exemple", "Douala", ["SAP", "fiscalité", "master"])));

    [Fact]
    public void UC062_R1_refuses_a_letter_too_short()
    {
        Assert.Throws<AiOutputRejected>(() => CoverLetterRules.Check("Bonjour, je suis motivée.", Facts, OfferMention.None));
    }

    [Fact]
    public void UC062_R7_a_hand_edit_may_be_short_but_never_empty_nor_too_long()
    {
        Assert.Equal("Merci.", CoverLetterRules.Edited("  Merci.  "));
        Assert.Throws<CoverLetterBodyInvalid>(() => CoverLetterRules.Edited("   "));
        Assert.Throws<CoverLetterBodyInvalid>(() => CoverLetterRules.Edited(new string('a', CoverLetterRules.MaxBody + 1)));
    }

    [Fact]
    public void UC062_R7_a_letter_cannot_be_edited_before_it_is_written()
    {
        var letter = CoverLetter.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "formal", Now);

        Assert.Throws<CoverLetterNotReady>(() => letter.Edit("Mon texte", Now));
    }

    [Fact]
    public void UC062_R8_each_written_edited_or_restored_text_is_a_new_version()
    {
        var letter = CoverLetter.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "formal", Now);
        Assert.Null(letter.BodyReason);

        letter.Fill(Letter(), Now);
        Assert.Equal(TailoredCvVersionReasons.Generated, letter.BodyReason);

        letter.Edit("Mon texte", Now);
        Assert.Equal((TailoredCvVersionReasons.Edited, "Mon texte"), (letter.BodyReason, letter.Body));

        letter.Revert("Ancien texte", "modern", Now);
        Assert.Equal((TailoredCvVersionReasons.Restored, "Ancien texte", "modern"), (letter.BodyReason, letter.Body, letter.Tone));
    }
}