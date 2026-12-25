using CvIa.Domain.Cv;
using CvIa.Domain.Documents;
using CvIa.Domain.Documents.Errors;
using CvIa.UnitTests.Cv;

namespace CvIa.UnitTests.Documents;

/// <summary>UC-045 R2 : ce que chaque format montre ; UC-041 R3 : les modèles proposés par pays.</summary>
public sealed class CvFormatsTests
{
    private static readonly CvDocument Detailed = ACvDocument.Complete() with
    {
        Identity = ACvDocument.Complete().Identity with { BirthDate = "1998-04-12", Nationality = "Camerounaise", MaritalStatus = "Célibataire" },
        Referees = [new CvReferee("Paul Eto", "Chef comptable", "Sotraco", "+237677001122")],
    };

    [Fact]
    public void Africa_francophone_shows_the_photo_and_personal_details_but_no_referees()
    {
        var printable = CvFormats.Apply(Detailed, CvFormats.AfricaFr, showPhoto: true, hasPhoto: true);

        Assert.True(printable.ShowsPhoto);
        Assert.Equal("1998-04-12", printable.Document.Identity.BirthDate);
        Assert.Equal("Camerounaise", printable.Document.Identity.Nationality);
        Assert.Empty(printable.Document.Referees);
        Assert.Equal(CvSummaryTitle.Profile, printable.SummaryTitle);
    }

    [Fact]
    public void Africa_anglophone_shows_the_referees_but_no_personal_details()
    {
        var printable = CvFormats.Apply(Detailed, CvFormats.AfricaEn, showPhoto: true, hasPhoto: true);

        Assert.Single(printable.Document.Referees);
        Assert.Equal("", printable.Document.Identity.BirthDate);
        Assert.Equal("", printable.Document.Identity.MaritalStatus);
    }

    [Theory]
    [InlineData(CvFormats.Canada)]
    [InlineData(CvFormats.Usa)]
    public void Canada_and_the_usa_never_show_a_photo_or_personal_details(string format)
    {
        var printable = CvFormats.Apply(Detailed, format, showPhoto: true, hasPhoto: true);

        Assert.False(printable.ShowsPhoto);
        Assert.Equal("", printable.Document.Identity.BirthDate);
        Assert.Equal("", printable.Document.Identity.Nationality);
        Assert.Empty(printable.Document.Referees);
    }

    [Fact]
    public void The_usa_title_the_summary_Summary()
    {
        Assert.Equal(CvSummaryTitle.Summary, CvFormats.Apply(Detailed, CvFormats.Usa, false, false).SummaryTitle);
    }

    [Fact]
    public void France_shows_the_photo_only_when_chosen_and_present()
    {
        Assert.True(CvFormats.Apply(Detailed, CvFormats.France, showPhoto: true, hasPhoto: true).ShowsPhoto);
        Assert.False(CvFormats.Apply(Detailed, CvFormats.France, showPhoto: false, hasPhoto: true).ShowsPhoto);
        Assert.False(CvFormats.Apply(Detailed, CvFormats.France, showPhoto: true, hasPhoto: false).ShowsPhoto);
    }

    [Fact]
    public void UC099_europass_has_its_order_its_title_and_the_personal_details_that_were_given()
    {
        var printable = CvFormats.Apply(Detailed, CvFormats.Europass, showPhoto: true, hasPhoto: true);

        Assert.Equal((CvSectionOrder.Europass, CvSummaryTitle.AboutMe), (printable.Order, printable.SummaryTitle));
        Assert.True(printable.ShowsPhoto);
        Assert.Equal(("1998-04-12", "Camerounaise"), (printable.Document.Identity.BirthDate, printable.Document.Identity.Nationality));
        Assert.Equal("", printable.Document.Identity.MaritalStatus);
        Assert.Equal(CvSectionOrder.Usual, CvFormats.Apply(Detailed, CvFormats.France, true, true).Order);
    }

    [Fact]
    public void A_format_hides_only_in_its_copy_the_global_cv_keeps_everything()
    {
        _ = CvFormats.Apply(Detailed, CvFormats.Canada, true, true);

        Assert.Equal("1998-04-12", Detailed.Identity.BirthDate);
    }

    [Fact]
    public void A_template_not_offered_in_the_country_or_an_unknown_format_is_refused()
    {
        string[] offered = [CvTemplates.Classic, CvTemplates.Modern];
        var now = new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);

        Assert.Throws<CvTemplateNotAvailable>(() => CvLayout.Choose(Guid.CreateVersion7(), CvTemplates.Elegant, CvFormats.France, true, offered, now));
        Assert.Throws<CvTemplateNotAvailable>(() => CvLayout.Choose(Guid.CreateVersion7(), "fancy", CvFormats.France, true, offered, now));
        Assert.Throws<CvFormatUnknown>(() => CvLayout.Choose(Guid.CreateVersion7(), CvTemplates.Modern, "mars", true, offered, now));
        Assert.Equal(CvTemplates.Modern, CvLayout.Choose(Guid.CreateVersion7(), CvTemplates.Modern, CvFormats.Canada, false, offered, now).Template);
    }
}