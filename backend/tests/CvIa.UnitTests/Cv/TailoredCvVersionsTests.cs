using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-064 (modifier), UC-065 (versions), UC-067 (mise à jour depuis le CV global).</summary>
public sealed class TailoredCvVersionsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);

    private static readonly CvDocument Global = CvDocument.Empty with
    {
        Identity = new CvIdentity("Awa Ngono", "Assistante", "Douala", "699000000", "awa@exemple.cm"),
        Experiences = [new CvExperience("Aide-comptable", "Sotraco", "Douala", "2021-01", "", ["Saisie des factures"])],
        Educations = [new CvEducation("BTS Comptabilité", "IUT de Douala", "Douala", "2020")],
        Skills = ["Sage", "Excel"],
    };

    private static readonly CvDocument Tailored = Global with
    {
        Identity = Global.Identity with { Headline = "Comptable" },
        Experiences = [new CvExperience("Comptable", "Sotraco", "Douala", "2021-01", "", ["Saisie des factures sur Sage"])],
        Skills = ["Excel", "Sage"],
    };

    private static TailoredCv Ready()
    {
        var cv = TailoredCv.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Comptable", Now);
        cv.Fill(new TailoredCvContent(Tailored, "fr", 40, 70));
        return cv;
    }

    [Fact]
    public void UC065_R1_generation_edit_restore_and_update_each_create_a_version_with_their_reason()
    {
        var cv = Ready();
        Assert.Equal(TailoredCvVersionReasons.Generated, cv.ContentReason);

        cv.Edit(Tailored with { Summary = "Comptable rigoureuse." }, 75);
        Assert.Equal((TailoredCvVersionReasons.Edited, 75), (cv.ContentReason, cv.Content!.ScoreAfter));

        cv.Revert(Tailored, 70);
        Assert.Equal(TailoredCvVersionReasons.Restored, cv.ContentReason);

        cv.Refresh(Tailored, 70);
        Assert.Equal(TailoredCvVersionReasons.Updated, cv.ContentReason);
    }

    [Fact]
    public void UC064_a_cv_still_being_generated_cannot_be_edited()
    {
        var cv = TailoredCv.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), "Comptable", Now);

        Assert.Throws<TailoredCvNotReady>(() => cv.Edit(Tailored, 70));
    }

    [Fact]
    public void UC067_R2_copies_additions_and_changed_facts_but_keeps_the_tailored_texts()
    {
        var changed = Global with
        {
            Identity = Global.Identity with { Phone = "677000000" },
            Experiences = [Global.Experiences[0] with { End = "2025-06" }, new CvExperience("Stagiaire", "Orange", "Douala", "2019-06", "2019-09", [])],
            Skills = ["Sage", "Excel", "Paie"],
        };

        var refreshed = TailoredCvRules.Refresh(changed, Tailored);

        Assert.Equal(("677000000", "Comptable"), (refreshed.Identity.Phone, refreshed.Identity.Headline));
        Assert.Equal(2, refreshed.Experiences.Count);
        Assert.Equal(("Comptable", "2025-06"), (refreshed.Experiences[0].Title, refreshed.Experiences[0].End));
        Assert.Equal(["Saisie des factures sur Sage"], refreshed.Experiences[0].Missions);
        Assert.Equal("Orange", refreshed.Experiences[1].Company);
        Assert.Equal(["Excel", "Sage", "Paie"], refreshed.Skills);
    }

    [Fact]
    public void UC067_R3_never_removes_what_the_global_cv_dropped()
    {
        var shorter = Global with { Skills = ["Sage"], Educations = [] };

        var refreshed = TailoredCvRules.Refresh(shorter, Tailored);

        Assert.Equal(["Excel", "Sage"], refreshed.Skills);
        Assert.Single(refreshed.Educations);
        Assert.False(TailoredCvRules.NeedsRefresh(shorter, Tailored));
    }

    [Fact]
    public void UC067_R1_lists_only_the_cvs_the_global_cv_would_change()
    {
        Assert.False(TailoredCvRules.NeedsRefresh(Global, Tailored));
        Assert.True(TailoredCvRules.NeedsRefresh(Global with { Skills = ["Sage", "Excel", "Paie"] }, Tailored));
    }

    [Fact]
    public void UC069_a_reworded_skill_is_not_a_missing_one_once_the_original_cv_is_known()
    {
        var reworded = Global with { Skills = ["Microsoft Excel", "Logiciel Sage"] };

        Assert.False(TailoredCvRules.NeedsRefresh(Global, reworded, original: Global));
        Assert.Equal(
            ["Microsoft Excel", "Logiciel Sage", "Paie"],
            TailoredCvRules.Refresh(Global with { Skills = [.. Global.Skills, "Paie"] }, reworded, original: Global).Skills);
    }
}