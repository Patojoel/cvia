using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-060 R3 (rien d'inventé), R9 (titre), UC-061 R2 (renommer, dupliquer).</summary>
public sealed class TailoredCvTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);

    private static readonly CvDocument Global = CvDocument.Empty with
    {
        Identity = new CvIdentity("Awa Ngono", "Assistante", "Douala", "699000000", "awa@exemple.cm"),
        Summary = "Assistante administrative depuis 2021.",
        Experiences = [new CvExperience("Aide-comptable", "Sotraco", "Douala", "2021-01", "", ["Saisie de 300 factures par mois"])],
        Educations = [new CvEducation("BTS Comptabilité", "IUT de Douala", "Douala", "2020")],
        Skills = ["Sage", "Excel"],
    };

    [Fact]
    public void UC060_R3_keeps_every_fact_of_the_global_cv_and_takes_the_rewritten_texts()
    {
        var proposal = Global with
        {
            Identity = new CvIdentity("Autre Nom", "Comptable", "Paris", "600000000", "faux@exemple.cm"),
            Summary = "Comptable rigoureuse depuis 2021.",
            Experiences = [new CvExperience("Comptable", "SOTRACO", "Yaoundé", "2021-01", "2024", ["Saisie de 300 factures par mois sur Sage"])],
            Skills = ["excel", "SAGE"],
        };

        var kept = TailoredCvRules.KeepFacts(Global, proposal);

        Assert.Equal(Global.Identity with { Headline = "Comptable" }, kept.Identity);
        Assert.Equal("Comptable rigoureuse depuis 2021.", kept.Summary);
        var experience = Assert.Single(kept.Experiences);
        Assert.Equal(("Comptable", "Sotraco", "Douala", "2021-01", ""), (experience.Title, experience.Company, experience.City, experience.Start, experience.End));
        Assert.Equal(["Saisie de 300 factures par mois sur Sage"], experience.Missions);
        Assert.Equal(["Excel", "Sage"], kept.Skills);
    }

    [Fact]
    public void UC060_R3_refuses_an_experience_or_a_degree_absent_from_the_global_cv()
    {
        var newJob = Global with { Experiences = [new CvExperience("Chef comptable", "Total", "Douala", "2018", "2020", [])] };
        var newDegree = Global with { Educations = [new CvEducation("Master", "ESSEC", "Douala", "2022")] };

        Assert.Throws<AiOutputRejected>(() => TailoredCvRules.KeepFacts(Global, newJob));
        Assert.Throws<AiOutputRejected>(() => TailoredCvRules.KeepFacts(Global, newDegree));
    }

    [Fact]
    public void UC060_R3_drops_an_invented_skill_and_keeps_the_original_text_when_a_number_is_added()
    {
        var proposal = Global with
        {
            Summary = "Assistante administrative depuis 2015.",
            Experiences = [Global.Experiences[0] with { Missions = ["Saisie de 900 factures par mois"] }],
            Skills = ["Sage", "SAP"],
        };

        var kept = TailoredCvRules.KeepFacts(Global, proposal);

        Assert.Equal(Global.Summary, kept.Summary);
        Assert.Equal(Global.Experiences[0].Missions, kept.Experiences[0].Missions);
        Assert.Equal(["Sage"], kept.Skills);
    }

    [Fact]
    public void UC060_R9_the_title_is_cut_to_60_characters()
    {
        var cv = TailoredCv.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), new string('a', 80), Now);

        Assert.Equal(60, cv.Title.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void UC061_R2_refuses_an_empty_or_too_long_title(string title)
    {
        var cv = TailoredCv.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Comptable", Now);

        Assert.Throws<TailoredCvTitleInvalid>(() => cv.Rename(title));
        Assert.Throws<TailoredCvTitleInvalid>(() => cv.Rename(new string('a', 61)));
    }

    [Fact]
    public void UC061_R2_only_a_ready_cv_is_duplicated_into_an_independent_copy()
    {
        var cv = TailoredCv.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Comptable", Now);
        Assert.Throws<TailoredCvNotReady>(() => cv.Duplicate(Guid.CreateVersion7(), Now));

        cv.Fill(new TailoredCvContent(Global, "fr", 40, 80));
        var copy = cv.Duplicate(Guid.CreateVersion7(), Now);

        Assert.NotEqual(cv.Id, copy.Id);
        Assert.Null(copy.JobId);
        Assert.Equal(cv.Content, copy.Content);
        Assert.True(copy.IsNew);
    }

    [Fact]
    public void UC060_R4_the_language_is_french_or_english()
    {
        Assert.Equal("en", TailoredCvRules.Language("en"));
        Assert.Throws<TailoredCvLanguageInvalid>(() => TailoredCvRules.Language("de"));
    }
}