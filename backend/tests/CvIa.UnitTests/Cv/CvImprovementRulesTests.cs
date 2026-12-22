using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-047 : sections améliorables, coût, et ce que l'on garde d'une proposition de l'IA.</summary>
public sealed class CvImprovementRulesTests
{
    [Theory]
    [InlineData("experiences")]
    [InlineData("educations")]
    [InlineData("identity")]
    [InlineData("languages")]
    public void R2_experiences_educations_and_identity_are_never_improved(string section) =>
        Assert.Throws<CvSectionNotImprovable>(() => CvImprovementRules.Parse(["summary", section]));

    [Fact]
    public void R2_an_empty_request_is_refused() =>
        Assert.Throws<CvSectionNotImprovable>(() => CvImprovementRules.Parse([]));

    [Fact]
    public void R7_one_section_costs_1_credit_and_several_cost_2()
    {
        Assert.Equal(1, CvImprovementRules.Credits(CvImprovementRules.Parse(["summary", "summary"])));
        Assert.Equal(2, CvImprovementRules.Credits(CvImprovementRules.Parse(["headline", "summary", "skills", "projects", "volunteering", "interests"])));
    }

    [Fact]
    public void R10_an_empty_section_cannot_be_improved()
    {
        var cv = ACvDocument.Complete() with { Summary = " " };

        Assert.Throws<CvSectionEmpty>(() => CvImprovementRules.CheckFilled(cv, [CvSection.Summary]));
        Assert.Throws<CvSectionEmpty>(() => CvImprovementRules.CheckFilled(cv, [CvSection.Volunteering]));
        CvImprovementRules.CheckFilled(cv, [CvSection.Skills, CvSection.Projects]);
    }

    [Fact]
    public void R3_only_the_requested_sections_take_the_proposed_text()
    {
        var cv = ACvDocument.Complete();
        var proposal = cv with
        {
            Summary = "Assistante comptable rigoureuse, à l'aise avec les clôtures mensuelles.",
            Experiences = [new CvExperience("Directrice financière", "Orange", "Paris", "2010-01", "", ["Tout."])],
            Interests = ["Lecture d'essais"],
        };

        var kept = CvImprovementRules.Keep(cv, proposal, [CvSection.Summary]);

        Assert.Equal(proposal.Summary, kept.Summary);
        Assert.Equal(cv.Experiences, kept.Experiences);
        Assert.Equal(cv.Interests, kept.Interests);
        Assert.True(CvImprovementRules.Changes(cv, kept, [CvSection.Summary]));
    }

    [Fact]
    public void R3_a_text_that_adds_a_number_absent_from_the_cv_keeps_the_original()
    {
        var cv = ACvDocument.Complete();
        var proposal = cv with { Summary = "Assistante comptable avec 12 ans d'expérience." };

        var kept = CvImprovementRules.Keep(cv, proposal, [CvSection.Summary]);

        Assert.Equal(cv.Summary, kept.Summary);
        Assert.False(CvImprovementRules.Changes(cv, kept, [CvSection.Summary]));
    }

    [Fact]
    public void R3_a_number_already_in_the_cv_may_be_reused()
    {
        var cv = ACvDocument.Complete();
        var proposal = cv with { Summary = "Assistante comptable, saisie de 300 factures par mois." };

        Assert.Equal(proposal.Summary, CvImprovementRules.Keep(cv, proposal, [CvSection.Summary]).Summary);
    }

    [Fact]
    public void R3_skills_may_be_regrouped_but_never_become_more_numerous()
    {
        var cv = ACvDocument.Complete();
        var regrouped = cv with { Skills = ["Logiciels : Sage, Excel", "Fiscalité : TVA", "Rapprochement bancaire et paie"] };
        var longer = cv with { Skills = [.. cv.Skills, "SAP"] };

        Assert.Equal(regrouped.Skills, CvImprovementRules.Keep(cv, regrouped, [CvSection.Skills]).Skills);
        Assert.Equal(cv.Skills, CvImprovementRules.Keep(cv, longer, [CvSection.Skills]).Skills);
    }

    [Fact]
    public void R3_projects_keep_their_names_and_count_only_descriptions_change()
    {
        var cv = ACvDocument.Complete();
        var renamed = cv with { Projects = [new CvProject("Autre nom", "Suivi hebdomadaire de la trésorerie sous Excel.")] };
        var extra = cv with { Projects = [.. renamed.Projects, new CvProject("Inventé", "Projet inventé.")] };

        var kept = CvImprovementRules.Keep(cv, renamed, [CvSection.Projects]);

        Assert.Equal("Tableau de trésorerie", kept.Projects[0].Name);
        Assert.Equal("Suivi hebdomadaire de la trésorerie sous Excel.", kept.Projects[0].Description);
        Assert.Equal(cv.Projects, CvImprovementRules.Keep(cv, extra, [CvSection.Projects]).Projects);
    }
}