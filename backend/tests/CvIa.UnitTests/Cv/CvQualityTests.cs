using CvIa.Domain.Cv;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-095 : l'assistant relit, le domaine note sur 100 et dit quoi reprendre.</summary>
public sealed class CvQualityTests
{
    private static readonly CvReview Praise = new("clear", "specific", [], ["M0.0", "M0.1"], "coherent", "clean");

    [Fact]
    public void UC095_R11_a_precise_cv_gets_100_and_nothing_to_redo()
    {
        var quality = CvQualityScoring.Rate(Complete(), Praise);

        Assert.Equal(100, quality.Value());
        Assert.Equal(["contact", "title", "summary", "missions", "precision", "dates", "degree", "skills", "language"], quality.Parts.Select(p => p.Code));
        Assert.Equal([10, 10, 15, 30, 10, 5, 5, 10, 5], quality.Parts.Select(p => p.Max));
        Assert.Empty(quality.Weaknesses);
    }

    [Fact]
    public void UC095_an_empty_cv_gets_0_whatever_the_assistant_says()
    {
        var quality = CvQualityScoring.Rate(CvDocument.Empty, Praise with { Language = "many_errors" });

        Assert.Equal(0, quality.Value());
        Assert.Equal("NO_EXPERIENCE", quality.Weaknesses[0].Code);
        Assert.Equal(CvQualityScoring.MaxWeaknesses, quality.Weaknesses.Count);
    }

    [Fact]
    public void UC095_R12_a_cv_filled_with_azerty_stays_under_30_and_its_lines_are_shown()
    {
        const string junk = "azerty azerty";
        var cv = Complete() with
        {
            Identity = Complete().Identity with { Headline = junk },
            Summary = junk,
            Experiences = [new CvExperience(junk, junk, "", "2020", "2021", ["azerty 1", "azerty 2"])],
            Educations = [new CvEducation(junk, junk, "", "2019")],
            Skills = [junk],
            Projects = [],
        };

        var quality = CvQualityScoring.Rate(
            cv, new CvReview("meaningless", "meaningless", [new("M0.0", "meaningless"), new("M0.1", "meaningless")], ["M0.0"], "unrelated", "many_errors"));

        Assert.True(quality.Value() < 30, $"{quality.Value()}");
        Assert.Contains(new CvWeakness("LINE_MEANINGLESS", "experiences", "azerty 1"), quality.Weaknesses);
    }

    [Fact]
    public void UC095_R12_the_costliest_weakness_comes_first_with_its_line_and_its_section()
    {
        var quality = CvQualityScoring.Rate(Complete(), Praise with { Weak = [new("M0.1", "vague"), new("M9.9", "vague"), new("S0", "vague")], Skills = "partly" });

        Assert.Equal(new CvWeakness("LINE_VAGUE", "experiences", "Préparation des déclarations de TVA."), quality.Weaknesses[0]);
        Assert.Single(quality.Weaknesses, w => w.Code == "LINE_VAGUE");
        Assert.Contains(quality.Weaknesses, w => w is { Code: "SKILLS_PARTLY", Section: "skills" });
    }

    [Fact]
    public void UC095_R15_a_first_cv_without_a_job_is_not_punished_twice()
    {
        var cv = Complete() with { Experiences = [] };

        var quality = CvQualityScoring.Rate(cv, Praise with { Precise = ["P0"] });

        Assert.Equal(5, quality.Parts.Single(p => p.Code == "dates").Points);
        Assert.Equal(30, quality.Parts.Single(p => p.Code == "missions").Points); // son projet compte
    }

    private static CvDocument Complete() => ACvDocument.Complete() with
    {
        Experiences =
        [
            new CvExperience("Aide-comptable", "Sotraco", "Douala", "2022-01", "", ["Saisie de 300 factures par mois.", "Préparation des déclarations de TVA.", "Classement des pièces."]),
        ],
        Projects = [new CvProject("Tableau de trésorerie", "Suivi hebdomadaire sous Excel."), new CvProject("Caisse", "Tenue de la caisse d'une association.")],
    };
}

/// <summary>UC-094 et UC-095 : un score demandé, calculé, puis à refaire quand le CV change.</summary>
public sealed class CvAssessmentTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);
    private static readonly CvQuality Quality = new([new CvQualityPart("contact", 10, 10)], []);

    [Fact]
    public void A_score_is_ready_only_for_the_content_it_rated()
    {
        var assessment = new CvAssessment<CvQuality>(Guid.CreateVersion7(), Guid.CreateVersion7());
        assessment.Request(Guid.CreateVersion7(), "premier", Now);
        assessment.Fill("premier", Quality, Now);

        Assert.True(assessment.IsReadyFor("premier"));
        Assert.False(assessment.IsReadyFor("second"));

        assessment.Request(Guid.CreateVersion7(), "second", Now);
        Assert.Equal("premier", assessment.Result!.SourceHash); // le dernier score reste affiché pendant le nouveau calcul
    }

    [Fact]
    public void At_most_20_free_scores_in_24_hours()
    {
        CvAssessmentRules.CheckDailyLimit(CvAssessmentRules.DailyLimit - 1);

        Assert.Throws<CvIa.Domain.Cv.Errors.CvScoreDailyLimit>(() => CvAssessmentRules.CheckDailyLimit(CvAssessmentRules.DailyLimit));
    }
}