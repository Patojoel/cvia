using CvIa.Domain.Cv;

namespace CvIa.UnitTests.Cv;

/// <summary>R5 du PRD : l'assistant met en forme, il n'ajoute ni chiffre, ni date, ni poste, ni contact.</summary>
public sealed class CvFactsTests
{
    [Fact]
    public void A_number_absent_from_the_source_is_an_addition()
    {
        Assert.True(CvFacts.AddsNumbers("Saisie des factures.", "Saisie de 300 factures par mois."));
    }

    [Fact]
    public void Numbers_already_in_the_source_are_not_an_addition()
    {
        Assert.False(CvFacts.AddsNumbers("saisie de 300 factures, tva en 2023", "Saisie de 300 factures. Déclarations de TVA en 2023."));
    }

    [Fact]
    public void Composing_keeps_every_fact_of_the_answers_and_takes_only_the_rewritten_texts()
    {
        var answers = ACvDocument.Complete();

        var composed = CvFacts.KeepFacts(answers, "Résumé mieux écrit.", [["Saisie de 300 factures par mois.", "Déclarations de TVA."]]);

        Assert.Equal("Résumé mieux écrit.", composed.Summary);
        Assert.Equal(["Saisie de 300 factures par mois.", "Déclarations de TVA."], composed.Experiences[0].Missions);
        Assert.Equal(answers.Identity, composed.Identity);
        Assert.Equal(answers.Experiences[0] with { Missions = composed.Experiences[0].Missions }, composed.Experiences[0]);
        Assert.Equal(answers.Educations, composed.Educations);
        Assert.Equal(answers.Skills, composed.Skills);
    }

    [Fact]
    public void A_rewritten_text_that_adds_a_number_is_dropped_for_the_candidates_own_text()
    {
        var answers = ACvDocument.Complete();

        var composed = CvFacts.KeepFacts(answers, "Dix ans d'expérience, 50 clients.", [["Saisie de 900 factures par mois."]]);

        Assert.Equal(answers.Summary, composed.Summary);
        Assert.Equal(answers.Experiences[0].Missions, composed.Experiences[0].Missions);
    }

    [Fact]
    public void Missions_for_a_different_number_of_positions_are_ignored()
    {
        var answers = ACvDocument.Complete();

        var composed = CvFacts.KeepFacts(answers, "", [["Une mission."], ["Un poste inventé."]]);

        Assert.Equal(answers.Summary, composed.Summary);
        Assert.Equal(answers.Experiences, composed.Experiences);
    }

    [Fact]
    public void A_read_cv_whose_years_email_and_phone_are_in_the_source_invents_nothing()
    {
        const string source = "Awa Ngono\n+237 699 88 77 66 awa@example.cm\nAide-comptable Sotraco janvier 2022\nLicence 2021";
        var read = ACvDocument.Complete() with { Identity = ACvDocument.Complete().Identity with { Email = "awa@example.cm" } };

        Assert.False(CvFacts.InventsFacts(source, read));
    }

    [Theory]
    [InlineData("Awa Ngono +237 699 88 77 66 aide-comptable 2022")] // l'année du diplôme manque
    [InlineData("Awa Ngono aide-comptable 2022 licence 2021")] // le téléphone manque
    public void A_read_cv_with_a_year_or_phone_absent_from_the_source_invents_facts(string source)
    {
        Assert.True(CvFacts.InventsFacts(source, ACvDocument.Complete()));
    }

    [Fact]
    public void A_read_cv_with_an_email_absent_from_the_source_invents_facts()
    {
        const string source = "Awa Ngono +237699887766 2022 2021";
        var read = ACvDocument.Complete() with { Identity = ACvDocument.Complete().Identity with { Email = "awa@example.cm" } };

        Assert.True(CvFacts.InventsFacts(source, read));
    }
}