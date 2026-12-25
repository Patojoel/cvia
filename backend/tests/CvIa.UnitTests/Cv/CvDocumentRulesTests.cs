using CvIa.Domain.Cv;
using CvIa.Domain.Cv.Errors;

namespace CvIa.UnitTests.Cv;

/// <summary>Les bornes d'un document de CV, appliquées au candidat comme à l'IA (R7 du PRD).</summary>
public sealed class CvDocumentRulesTests
{
    [Fact]
    public void A_complete_cv_and_an_empty_cv_are_both_valid()
    {
        Assert.Same(CvDocument.Empty, CvDocumentRules.Validate(CvDocument.Empty));
        _ = CvDocumentRules.Validate(ACvDocument.Complete());
    }

    [Fact]
    public void A_too_long_summary_is_refused()
    {
        var cv = ACvDocument.Complete() with { Summary = new string('a', CvDocumentRules.LongText + 1) };

        Assert.Throws<CvDocumentInvalid>(() => CvDocumentRules.Validate(cv));
    }

    [Fact]
    public void A_cv_of_more_than_40_000_characters_is_refused_even_when_each_text_is_short_enough()
    {
        // 19 textes de 2 000 caractères passent ; avec 21, le CV dépasse 40 000 caractères.
        Assert.Equal(40_000, CvDocumentRules.MaxText);
        _ = CvDocumentRules.Validate(CvOf(missions: 19));

        Assert.Throws<CvDocumentInvalid>(() => CvDocumentRules.Validate(CvOf(missions: 21)));
    }

    private static CvDocument CvOf(int missions) => CvDocument.Empty with
    {
        Experiences = [.. Enumerable.Repeat(new string('a', CvDocumentRules.LongText), missions)
            .Chunk(CvDocumentRules.MaxMissions)
            .Select(texts => new CvExperience("Comptable", "Société Exemple", "Douala", "2021-01", "", texts))],
    };

    [Fact]
    public void Too_many_skills_are_refused()
    {
        var cv = ACvDocument.Complete() with { Skills = Enumerable.Range(0, CvDocumentRules.MaxTags + 1).Select(i => $"S{i}").ToList() };

        Assert.Throws<CvDocumentInvalid>(() => CvDocumentRules.Validate(cv));
    }

    [Theory]
    [InlineData("2022-13")]
    [InlineData("janvier")]
    [InlineData("22")]
    public void A_badly_written_date_is_refused(string start)
    {
        var cv = ACvDocument.Complete();
        var experience = cv.Experiences[0] with { Start = start };

        Assert.Throws<CvDocumentInvalid>(() => CvDocumentRules.Validate(cv with { Experiences = [experience] }));
    }

    [Fact]
    public void A_missing_section_sent_as_null_is_refused()
    {
        var cv = ACvDocument.Complete() with { Skills = null! };

        Assert.Throws<CvDocumentInvalid>(() => CvDocumentRules.Validate(cv));
    }

    [Theory]
    [InlineData("12/04/1998")]
    [InlineData("1998-13-01")]
    [InlineData("1998-04")]
    public void A_birth_date_not_written_year_month_day_is_refused(string birthDate)
    {
        var cv = ACvDocument.Complete();

        Assert.Throws<CvDocumentInvalid>(() => CvDocumentRules.Validate(cv with { Identity = cv.Identity with { BirthDate = birthDate } }));
    }

    [Fact]
    public void Personal_details_and_referees_are_optional_and_bounded()
    {
        var cv = ACvDocument.Complete();
        var detailed = cv with
        {
            Identity = cv.Identity with { BirthDate = "1998-04-12", Nationality = "Camerounaise", MaritalStatus = "Célibataire" },
            Referees = [new CvReferee("Paul Eto", "Chef comptable", "Sotraco", "+237677001122")],
        };
        _ = CvDocumentRules.Validate(detailed);

        var tooMany = Enumerable.Range(0, CvDocumentRules.MaxReferees + 1).Select(i => new CvReferee($"R{i}", "", "", "")).ToList();
        Assert.Throws<CvDocumentInvalid>(() => CvDocumentRules.Validate(cv with { Referees = tooMany }));
    }
}