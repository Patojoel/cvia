using CvIa.Domain.Cv;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-035 (CVG-05) : note sur 100 et 3 à 5 conseils, calcul pur.</summary>
public sealed class CvScoreTests
{
    [Fact]
    public void A_complete_cv_scores_100_and_still_gets_3_general_tips()
    {
        var score = CvScore.Of(ACvDocument.Complete());

        Assert.Equal(100, score.Value);
        Assert.Equal(["TAILOR_TO_EACH_OFFER", "PROOFREAD", "KEEP_IT_SHORT"], score.Tips);
    }

    [Fact]
    public void An_empty_cv_scores_0_and_gets_the_5_most_rewarding_tips()
    {
        var score = CvScore.Of(CvDocument.Empty);

        Assert.Equal(0, score.Value);
        Assert.Equal(5, score.Tips.Count);
        Assert.Equal(["COMPLETE_IDENTITY", "ADD_EXPERIENCE", "ADD_SUMMARY", "DETAIL_MISSIONS", "QUANTIFY_ACHIEVEMENT"], score.Tips);
    }

    [Fact]
    public void A_missing_summary_costs_15_points_and_is_the_first_tip()
    {
        var score = CvScore.Of(ACvDocument.Complete() with { Summary = "" });

        Assert.Equal(85, score.Value);
        Assert.Equal("ADD_SUMMARY", score.Tips[0]);
        Assert.Contains("LENGTHEN_SUMMARY", score.Tips);
        Assert.InRange(score.Tips.Count, CvScore.MinTips, CvScore.MaxTips);
    }

    [Fact]
    public void Missions_without_a_figure_ask_to_quantify_an_achievement()
    {
        var cv = ACvDocument.Complete();
        var experience = cv.Experiences[0] with { Missions = ["Saisie des factures.", "Préparation des déclarations de TVA."] };

        var score = CvScore.Of(cv with { Experiences = [experience] });

        Assert.Equal(90, score.Value);
        Assert.Equal("QUANTIFY_ACHIEVEMENT", score.Tips[0]);
    }

    [Fact]
    public void A_language_without_level_asks_for_the_level()
    {
        var cv = ACvDocument.Complete();

        var score = CvScore.Of(cv with { Languages = [new CvLanguage("Anglais", "")] });

        Assert.Equal(90, score.Value);
        Assert.Contains("ADD_LANGUAGE_LEVEL", score.Tips);
    }
}