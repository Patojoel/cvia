using CvIa.Domain.Cv;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-094 : l'assistant dit quelle ligne prouve quoi, le domaine compte. Mêmes CV fictifs que l'essai sur le vrai modèle.</summary>
public sealed class OfferScoreTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private static readonly CvDocument Amina = CvDocument.Empty with
    {
        Identity = new CvIdentity("Amina Ngo", "Comptable", "Douala", "", ""),
        Experiences =
        [
            new CvExperience("Aide-comptable", "Cabinet Mbarga", "Douala", "2022-01", "2024-06", ["Factures clients sur Sage", "Rapprochements bancaires mensuels"]),
        ],
        Educations = [new CvEducation("BTS Comptabilité", "IUT de Douala", "Douala", "2021")],
        Skills = ["Excel", "Sage"],
    };

    private static readonly OfferGrid Grid = new(
        [
            Mission("Saisie des factures", "Saisir les factures"),
            Mission("Rapprochements bancaires", "Effectuer les rapprochements bancaires"),
            Mission("Déclarations fiscales", "Préparer les déclarations fiscales"),
            Tool("Sage"),
            Tool("Excel"),
        ],
        Years: 2, DiplomaLevel: 2, DiplomaField: "Comptabilité");

    private static readonly OfferJudgement Judged = new(
        [Covered(0, "M0.0"), Covered(1, "M0.1"), Absent(2), Covered(3, "S1"), Partial(4, "S0")], ["T0"], "E0", 2, DiplomaFits: true);

    [Fact]
    public void UC094_R2_R3_each_demand_gets_a_level_and_the_line_that_proves_it()
    {
        var score = OfferScoring.Judge(Grid, Judged, Amina, Now);

        Assert.Equal(
            [OfferDemandLevels.Reworded, OfferDemandLevels.Proven, OfferDemandLevels.Absent, OfferDemandLevels.Proven, OfferDemandLevels.Partial],
            score.Demands.Select(d => d.Level));
        Assert.Equal("Factures clients sur Sage", score.Demands[0].Proof);
        Assert.Equal(("experience", "Cabinet Mbarga"), (score.Demands[0].FoundIn, score.Demands[0].FoundAt));
        // Sage n'est listé que dans les compétences, mais une mission le nomme : il a servi.
        Assert.Equal("Factures clients sur Sage", score.Demands[3].Proof);
        Assert.Equal("skills", score.Demands[4].FoundIn);
        Assert.False(score.Demands[2].IsFound);
    }

    [Fact]
    public void UC094_R4_the_code_counts_the_points_on_100()
    {
        var score = OfferScoring.Judge(Grid, Judged, Amina, Now);

        // 5 demandes essentielles : (70 + 100 + 0 + 100 + 40) / 500 de 70 points, puis 2 ans et demi pour 2 ans, puis le BTS demandé.
        Assert.Equal([new("demands", 43, 70), new("experience", 20, 20), new OfferScorePart("diploma", 10, 10)], score.Parts());
        Assert.Equal(73, score.Value());
    }

    [Fact]
    public void UC094_R4_an_essential_demand_weighs_three_times_a_plus()
    {
        var grid = Grid with { Demands = [Mission("Saisie des factures", "Saisir les factures"), Tool("Paie") with { IsEssential = false }], Years = 0, DiplomaLevel = -1 };

        var one = OfferScoring.Judge(grid, Only(Covered(0, "M0.0")), Amina with { Skills = [] }, Now);

        Assert.Equal([new OfferScorePart("demands", 53, 100)], one.Parts()); // 3 × 0,7 sur 4
    }

    [Fact]
    public void UC094_R5_ten_years_and_a_master_give_a_lower_score_than_two_years_and_a_bts()
    {
        var junior = OfferScoring.Judge(Grid, Judged, Amina, Now);
        var senior = OfferScoring.Judge(Grid with { Years = 10, DiplomaLevel = 5 }, Judged, Amina, Now);

        Assert.Equal(new OfferExperience(10, 30), senior.Experience);
        Assert.Equal(0, senior.Parts()[2].Points);
        Assert.True(senior.Value() < junior.Value() - 20);
    }

    [Fact]
    public void UC094_R5_two_jobs_at_the_same_time_count_once_and_another_trade_does_not_count()
    {
        var cv = Amina with
        {
            Experiences =
            [
                Job("Aide-comptable", "2022-01", "2022-12"), Job("Comptable", "2022-07", "2023-06"), Job("Caissière", "2015", "2020"),
                Job("Comptable", "2026-11", ""), Job("Comptable", "", ""),
            ],
        };

        var score = OfferScoring.Judge(Grid, Judged with { RelatedJobs = ["T0", "T1", "T3", "T4", "T9"] }, cv, Now);

        Assert.Equal(18 + 2, score.Experience!.Months); // janvier 2022 à juin 2023, puis novembre et décembre 2026
    }

    [Theory]
    [InlineData(2, true, 1)]
    [InlineData(3, false, 0.5)]
    [InlineData(1, true, 0.5)]
    [InlineData(1, false, 0)]
    [InlineData(-1, false, 0)]
    public void UC094_R4_a_diploma_counts_by_its_level_and_its_field(int level, bool fits, double ratio) =>
        Assert.Equal(ratio, new OfferDiploma(2, "Comptabilité", level, fits, "").Ratio());

    [Fact]
    public void UC094_R6_a_cook_who_copies_the_words_of_the_offer_stays_under_30()
    {
        var cook = CvDocument.Empty with
        {
            Identity = new CvIdentity("Jean Eto", "Assistant comptable", "Douala", "", ""),
            Experiences = [new CvExperience("Cuisinier", "Le Wouri", "Douala", "2023-01", "2024-12", ["Préparer les plats"])],
            Skills = ["Sage", "Excel", "Fiscalité", "Déclarations fiscales"],
        };

        // Un assistant trop généreux : il croit tout ce que disent les compétences.
        var score = OfferScoring.Judge(
            Grid, new OfferJudgement([Covered(0, "S0"), Covered(1, "S1"), Covered(2, "S3"), Covered(3, "S0"), Covered(4, "S1")], [], "", -1, true), cook, Now);

        Assert.All(score.Demands, demand => Assert.Equal(OfferDemandLevels.Partial, demand.Level));
        Assert.True(score.Value() < 30, $"{score.Value()}");
    }

    [Fact]
    public void UC094_R2_a_line_that_does_not_exist_proves_nothing()
    {
        var score = OfferScoring.Judge(Grid, new OfferJudgement([Covered(0, "M7.7"), Covered(1), Covered(1, "M0.1")], ["T9"], "E9", 8, true), Amina, Now);

        Assert.All(score.Demands, demand => Assert.False(demand.IsFound));
        Assert.Equal(0, score.Value());
    }

    [Fact]
    public void UC094_R7_adapting_the_cv_never_lowers_a_demand_already_proven()
    {
        var before = OfferScoring.Judge(Grid, Judged, Amina, Now);
        var adapted = Amina with
        {
            Experiences = [Amina.Experiences[0] with { Missions = ["Saisie des factures clients sur Sage", "Rapprochements bancaires mensuels"] }],
        };

        // Le second jugement oublie les rapprochements : la preuve n'a pas bougé.
        var after = OfferScoring.Judge(Grid, Judged with { Verdicts = [Covered(0, "M0.0"), Covered(3, "S1"), Partial(4, "S0")] }, adapted, Now, before);

        Assert.Equal(OfferDemandLevels.Proven, after.Demands[0].Level);
        Assert.Equal(OfferDemandLevels.Proven, after.Demands[1].Level);
        Assert.True(after.Value() > before.Value());
    }

    [Fact]
    public void UC094_R7_a_proof_removed_from_the_cv_is_no_longer_kept()
    {
        var before = OfferScoring.Judge(Grid, Judged, Amina, Now);
        var edited = Amina with { Experiences = [Amina.Experiences[0] with { Missions = ["Factures clients sur Sage"] }] };

        var kept = OfferScoring.StillTrue(before, edited)!;

        Assert.Equal(["Saisie des factures", "Sage", "Excel"], kept.Demands.Select(d => d.Label));
    }

    [Fact]
    public void UC068_a_yes_counts_in_the_score_and_a_never_changes_nothing()
    {
        var score = OfferScoring.Judge(Grid, Judged, Amina, Now);

        var helped = score.With([Answer(OfferAnswerLevels.Some)]);
        var done = score.With([Answer(OfferAnswerLevels.Often)]);

        Assert.Equal((OfferDemandLevels.Partial, OfferDemandLevels.Proven), (helped.Demands[2].Level, done.Demands[2].Level));
        Assert.True(score.Value() < helped.Value() && helped.Value() < done.Value());
        Assert.Equal(score.Value(), score.With([Answer(OfferAnswerLevels.Never)]).Value());

        static OfferAnswer Answer(string level) => new("Déclarations fiscales", level, "Cabinet Mbarga", "Préparation des déclarations de TVA", Now);
    }

    [Fact]
    public void UC068_R3_at_most_6_questions_and_none_with_a_number_or_an_address()
    {
        var grid = new OfferGrid(Enumerable.Range(0, 9).Select(i => Tool($"Demande {(char)('a' + i)}")).ToList(), 0, -1, "");
        var verdicts = Enumerable.Range(0, 9).Select(i => new DemandVerdict(i, "absent", [], i == 0 ? "Avez-vous 5 ans ?" : "Avez-vous déjà fait cela ?", "Voir www.exemple.com", "")).ToList();

        var score = OfferScoring.Judge(grid, new OfferJudgement(verdicts, [], "", -1, false), Amina, Now);

        Assert.Equal(OfferScoring.MaxQuestions, score.Demands.Count(d => d.Question.Length > 0));
        Assert.Equal("", score.Demands[0].Question);
        Assert.All(score.Demands, demand => Assert.Equal("", demand.Statement));
    }

    [Theory]
    [InlineData("Déclarations fiscales", "Préparation de la déclaration fiscale", true)]
    [InlineData("Node.js", "API en Node.js", true)]
    [InlineData("C", "Permis B", false)]
    [InlineData("Saisie des factures", "Classement des pièces", false)]
    public void UC094_the_words_of_a_demand_are_found_whatever_the_accents_and_plurals(string label, string text, bool isSaid) =>
        Assert.Equal(isSaid, CvWords.Says(text, label));

    private static GridDemand Mission(string label, string wording) => new(label, wording, OfferDemandKinds.Mission, IsEssential: true);

    private static GridDemand Tool(string label) => new(label, label, OfferDemandKinds.Skill, IsEssential: true);

    private static DemandVerdict Covered(int demand, params string[] evidence) => new(demand, DemandVerdict.Covered, evidence, "", "", "");

    private static DemandVerdict Partial(int demand, params string[] evidence) => new(demand, DemandVerdict.Partial, evidence, "", "", "");

    private static DemandVerdict Absent(int demand) => new(demand, "absent", [], "", "", "");

    private static OfferJudgement Only(params DemandVerdict[] verdicts) => new(verdicts, [], "", -1, DiplomaFits: false);

    private static CvExperience Job(string title, string start, string end) => new(title, "Cabinet", "Douala", start, end, ["Factures"]);
}

/// <summary>UC-094 R1 : la grille vient d'un texte non fiable ; on n'en garde que des libellés courts.</summary>
public sealed class OfferGridTests
{
    private static readonly GridDemand Pay = new("Paie", "Calculer la paie", OfferDemandKinds.Mission, IsEssential: true);

    [Theory]
    [InlineData("Formation 677 12 34 56 WhatsApp")]
    [InlineData("bit.ly/3xYz")]
    [InlineData("wa.me/237677")]
    [InlineData("exemple.africa")]
    [InlineData("Venez vite vous former chez nous à Douala")]
    [InlineData("<b>Paie</b>")]
    [InlineData("")]
    public void UC094_an_advert_is_never_a_demand(string label) => Assert.Empty(OfferGridRules.Keep(Of(Pay with { Label = label })).Demands);

    [Theory]
    [InlineData("Node.js")]
    [InlineData("ASP.NET")]
    [InlineData("Norme ISO 9001")]
    public void UC094_a_tool_or_a_standard_stays_a_demand(string label) => Assert.Single(OfferGridRules.Keep(Of(Pay with { Label = label })).Demands);

    [Fact]
    public void UC094_R1_at_most_10_demands_without_duplicates()
    {
        var many = Enumerable.Range(0, 14).Select(i => Pay with { Label = $"Demande {(char)('a' + i)}" });

        var grid = OfferGridRules.Keep(new OfferGrid([Pay, Pay with { Label = "PAIE" }, .. many], 0, -1, ""));

        Assert.Equal(OfferGridRules.MaxDemands, grid.Demands.Count);
        Assert.Single(grid.Demands, d => d.Label.Equals("Paie", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void UC094_R1_impossible_values_are_brought_back_to_the_possible()
    {
        var grid = OfferGridRules.Keep(new OfferGrid([Pay with { Kind = "autre", IsEssential = false, Wording = "Voir www.exemple.com" }], 400, 99, "Droit 2024"));

        Assert.Equal((30, -1, ""), (grid.Years, grid.DiplomaLevel, grid.DiplomaField));
        Assert.Equal(new GridDemand("Paie", "Paie", OfferDemandKinds.Skill, IsEssential: true), Assert.Single(grid.Demands));
    }

    private static OfferGrid Of(GridDemand demand) => new([demand], 0, OfferGridRules.NoDiploma, "");
}