using CvIa.Application.Cv;
using CvIa.Domain.Cv;

namespace CvIa.UnitTests.Cv;

/// <summary>UC-045 R4 : un document enregistré en version 1 se relit en version 2, avec les nouveaux champs vides.</summary>
public sealed class CvDocumentJsonTests
{
    [Fact]
    public void A_version_1_document_reads_with_empty_personal_details_and_no_referees()
    {
        const string version1 = """
            {"identity":{"fullName":"Awa Ngono","headline":"","city":"","phone":"","email":""},
             "summary":"","experiences":[],"educations":[],"skills":[],"languages":[],"projects":[],"volunteering":[],"interests":[]}
            """;

        var cv = CvDocumentJson.Deserialize(version1);

        Assert.Equal("Awa Ngono", cv.Identity.FullName);
        Assert.Equal("", cv.Identity.BirthDate);
        Assert.Equal("", cv.Identity.Nationality);
        Assert.Equal("", cv.Identity.MaritalStatus);
        Assert.Empty(cv.Referees);
    }

    [Fact]
    public void A_version_2_document_keeps_its_personal_details_and_referees()
    {
        var cv = ACvDocument.Complete() with
        {
            Identity = ACvDocument.Complete().Identity with { BirthDate = "1998-04-12", Nationality = "Camerounaise" },
            Referees = [new CvReferee("Paul Eto", "Chef comptable", "Sotraco", "+237677001122")],
        };

        var read = CvDocumentJson.Deserialize(CvDocumentJson.Serialize(cv));

        Assert.Equal("1998-04-12", read.Identity.BirthDate);
        Assert.Equal(cv.Referees, read.Referees);
    }
}