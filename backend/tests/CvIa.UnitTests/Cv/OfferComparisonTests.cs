using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-068 : ce que l'offre demande, où c'est dans le CV, et les réponses du candidat.</summary>
public sealed class OfferComparisonTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid User = Guid.CreateVersion7();

    private static readonly CvDocument Global = CvDocument.Empty with
    {
        Identity = new CvIdentity("Awa Ngono", "Caissière", "Douala", "", ""),
        Experiences = [new CvExperience("Aide-comptable", "Cabinet Mbarga", "Douala", "2022-01", "", ["Saisie des factures"])],
        Skills = ["Excel"],
    };

    private static readonly OfferDemandProposal Tva = new(
        "Déclarations fiscales", [], "Avez-vous déjà préparé une déclaration de TVA ?", "Préparation des déclarations de TVA", "Participation aux déclarations de TVA");

    private static readonly OfferDemandProposal Pay = new("Paie", [], "Avez-vous déjà calculé des salaires ?", "Calcul des salaires", "Aide au calcul des salaires");

    private static OfferComparison Ready(params OfferDemandProposal[] proposals)
    {
        var comparison = OfferComparison.Request(Guid.CreateVersion7(), User, Guid.CreateVersion7(), "hash", Now);
        comparison.Fill(OfferComparisonRules.Keep(proposals, Global));
        return comparison;
    }

    [Fact]
    public void UC068_R1_R2_a_demand_is_found_only_where_the_cv_says_it()
    {
        var demands = OfferComparisonRules.Keep(
            [new("Facturation", ["M0.0"], "", "", ""), new("Excel", ["S0"], "", "", ""), new("Paie", ["M9.9"], "Avez-vous déjà calculé des salaires ?", "", "")], Global);

        Assert.Equal(("experience", "Cabinet Mbarga"), (demands[0].FoundIn, demands[0].FoundAt));
        Assert.Equal("skills", demands[1].FoundIn);
        Assert.False(demands[2].IsFound);
    }

    [Fact]
    public void UC068_R3_at_most_8_demands_and_6_questions()
    {
        var many = Enumerable.Range(0, 12).Select(i => new OfferDemandProposal($"Demande {(char)('a' + i)}", [], "Avez-vous déjà fait cela ?", "", "")).ToList();

        Assert.Equal(6, OfferComparisonRules.Keep(many, Global).Count);
        Assert.Equal(8, OfferComparisonRules.Keep([.. Enumerable.Range(0, 5).Select(i => new OfferDemandProposal($"Trouvée {(char)('a' + i)}", ["S0"], "", "", "")), .. many], Global).Count);
    }

    [Theory]
    [InlineData("Gestion de 40 salariés")]
    [InlineData("Visitez www.exemple.com")]
    [InlineData("Écrivez à rh@exemple.com")]
    public void UC068_a_sentence_with_a_number_or_an_address_never_reaches_the_cv(string statement)
    {
        var demand = Assert.Single(OfferComparisonRules.Keep([Tva with { Statement = statement }], Global));

        Assert.Equal("", demand.Statement);
    }

    [Fact]
    public void UC068_R5_a_yes_adds_the_sentence_to_the_job_and_the_skill_to_the_global_cv()
    {
        var comparison = Ready(Tva, Pay);

        var added = comparison.Answer(
            [new("Déclarations fiscales", OfferAnswerLevels.Some, "Cabinet Mbarga", Tva.HelpStatement), new("Paie", OfferAnswerLevels.Never, "", "")], Global, Now);
        var cv = OfferComparison.AddAnswersTo(Global, added);

        Assert.Equal(["Saisie des factures", "Participation aux déclarations de TVA"], cv.Experiences[0].Missions);
        Assert.Equal(["Excel", "Déclarations fiscales"], cv.Skills);
        Assert.Equal(["Paie"], comparison.Absent);
        Assert.Equal("Participation aux déclarations de TVA", Assert.Single(comparison.Confirmed).Text);
        // Enregistrer deux fois n'écrit rien en double.
        var again = OfferComparison.AddAnswersTo(cv, added);
        Assert.Equal(cv.Skills, again.Skills);
        Assert.Equal(cv.Experiences[0].Missions, again.Experiences[0].Missions);
        Assert.Equal(Global.Skills, comparison.WithoutAnswers(cv).Skills);
        Assert.Equal(Global.Experiences[0].Missions, comparison.WithoutAnswers(cv).Experiences[0].Missions);
    }

    [Fact]
    public void UC068_R3_a_yes_somewhere_else_adds_only_the_skill()
    {
        var comparison = Ready(Tva);

        var added = comparison.Answer([new("Déclarations fiscales", OfferAnswerLevels.Often, "", Tva.Statement)], Global, Now);
        var cv = OfferComparison.AddAnswersTo(Global, added);

        Assert.Equal(["Saisie des factures"], cv.Experiences[0].Missions);
        Assert.Contains("Déclarations fiscales", cv.Skills);
    }

    [Theory]
    [InlineData("Inconnue", "often", "")]
    [InlineData("Paie", "maybe", "")]
    [InlineData("Paie", "often", "Entreprise inventée")]
    public void UC068_refuses_an_unknown_demand_level_or_place(string demand, string level, string place)
    {
        var comparison = Ready(Pay);

        Assert.Throws<OfferAnswersInvalid>(() => comparison.Answer([new(demand, level, place, Pay.Statement)], Global, Now));
    }

    [Fact]
    public void UC068_R4_only_the_sentence_the_candidate_read_enters_the_cv()
    {
        var comparison = Ready(Tva);

        Assert.Throws<OfferComparisonOutdated>(() =>
            comparison.Answer([new("Déclarations fiscales", OfferAnswerLevels.Often, "Cabinet Mbarga", "Une autre phrase")], Global, Now));
        Assert.Empty(comparison.Answers);
    }

    [Fact]
    public void UC068_R5_a_sentence_removed_from_the_cv_does_not_come_back_with_the_next_answer()
    {
        var comparison = Ready(Tva, Pay);
        comparison.Answer([new("Déclarations fiscales", OfferAnswerLevels.Often, "Cabinet Mbarga", Tva.Statement)], Global, Now);

        // Le candidat a retiré la phrase de son CV, puis répond à une autre question.
        var added = comparison.Answer([new("Paie", OfferAnswerLevels.Often, "Cabinet Mbarga", Pay.Statement)], Global, Now);

        Assert.Equal(["Saisie des factures", "Calcul des salaires"], OfferComparison.AddAnswersTo(Global, added).Experiences[0].Missions);
    }

    [Fact]
    public void UC068_R6_a_never_still_counts_while_the_offer_is_compared_again()
    {
        var comparison = Ready(Pay);
        comparison.Answer([new("Paie", OfferAnswerLevels.Never, "", "")], Global, Now);

        comparison.Restart(Guid.CreateVersion7(), "autre", Now);

        Assert.Equal(["Paie"], comparison.Absent);
    }

    [Theory]
    [InlineData("Formation 677 12 34 56 WhatsApp")]
    [InlineData("bit.ly/3xYz")]
    [InlineData("wa.me/237677")]
    [InlineData("exemple.africa")]
    [InlineData("Venez vite vous former chez nous à Douala")]
    [InlineData("<b>Paie</b>")]
    public void UC068_an_advert_is_never_a_demand(string label) => Assert.Empty(OfferComparisonRules.Keep([Pay with { Label = label }], Global));

    [Theory]
    [InlineData("Node.js")]
    [InlineData("ASP.NET")]
    [InlineData("Norme ISO 9001")]
    public void UC068_a_tool_or_a_standard_stays_a_demand(string label) => Assert.Single(OfferComparisonRules.Keep([Pay with { Label = label }], Global));

    [Fact]
    public void UC068_at_most_40_comparisons_in_24_hours()
    {
        OfferComparisonRules.CheckDailyLimit(OfferComparisonRules.DailyLimit - 1);

        Assert.Throws<OfferComparisonDailyLimit>(() => OfferComparisonRules.CheckDailyLimit(OfferComparisonRules.DailyLimit));
    }

    [Fact]
    public void UC068_R8_an_offer_is_far_when_less_than_a_third_is_found()
    {
        Assert.True(Ready(Tva, Pay, Pay with { Label = "Audit" }).IsFar);
        Assert.False(Ready(Tva, Pay).IsFar);
        Assert.False(Ready(Tva, Pay, Pay with { Label = "Audit" }, new("Excel", ["S0"], "", "", ""), new("Facturation", ["M0.0"], "", "", "")).IsFar);
    }
}

/// <summary>UC-068 : une phrase confirmée entre au CV dans la langue du CV.</summary>
public sealed class CvLanguagesTests
{
    [Fact]
    public void UC068_the_language_of_the_cv_is_read_from_its_small_words()
    {
        var french = CvDocument.Empty with { Experiences = [new CvExperience("Caissière", "Super U", "", "", "", ["Accueil des clients et tenue de la caisse"])] };
        var english = CvDocument.Empty with { Experiences = [new CvExperience("Cashier", "Mahima", "", "", "", ["Handled cash and card payments"])] };

        Assert.Equal("fr", CvLanguages.Of(french, "en"));
        Assert.Equal("en", CvLanguages.Of(english, "fr"));
        Assert.Equal("fr", CvLanguages.Of(CvDocument.Empty, "fr"));
        Assert.False(CvLanguages.IsWrittenIn("en", ["Commercial depuis 2019, avec une licence", "Experience in visiting outlets"]));
        Assert.True(CvLanguages.IsWrittenIn("en", ["Sales representative since 2019", "Excel"]));
    }
}