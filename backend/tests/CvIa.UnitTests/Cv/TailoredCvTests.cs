using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-060 R9 (titre), UC-061 R2 (renommer, dupliquer).</summary>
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