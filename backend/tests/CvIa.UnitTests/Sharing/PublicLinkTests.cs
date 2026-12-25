using CvIa.Domain.Cv;
using CvIa.Domain.Sharing;
using CvIa.UnitTests.Cv;

namespace CvIa.UnitTests.Sharing;

/// <summary>UC-100 : ce qu'une page publique montre.</summary>
public sealed class PublicLinkTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    private static readonly CvDocument Detailed = ACvDocument.Complete() with
    {
        Identity = new CvIdentity("Awa Ngono", "Comptable", "Douala", "699000000", "awa@exemple.test", "1998-04-12", "Camerounaise", "Célibataire"),
        Referees = [new CvReferee("Paul Eto", "Chef comptable", "Société Exemple", "+237677001122")],
    };

    [Fact]
    public void UC100_R3_private_details_and_referees_are_never_public()
    {
        var shown = CvPrivacy.ForPublic(Detailed, showsPhone: false);

        Assert.Equal(new CvIdentity("Awa Ngono", "Comptable", "Douala", "", "awa@exemple.test"), shown.Identity);
        Assert.Empty(shown.Referees);
        Assert.Equal(Detailed.Experiences, shown.Experiences);
    }

    [Fact]
    public void UC100_R3_the_phone_is_shown_only_when_chosen()
    {
        var link = PublicLink.Open(Guid.CreateVersion7(), Guid.CreateVersion7(), "jeton", PublicPageKinds.Cv, null, Now);

        Assert.False(link.ShowsPhone);
        link.ShowPhone(true);
        Assert.Equal("699000000", CvPrivacy.ForPublic(Detailed, link.ShowsPhone).Identity.Phone);
    }

    [Fact]
    public void UC100_a_portfolio_link_has_no_tailored_cv() =>
        Assert.Throws<ArgumentException>(() =>
            PublicLink.Open(Guid.CreateVersion7(), Guid.CreateVersion7(), "jeton", PublicPageKinds.Portfolio, Guid.CreateVersion7(), Now));
}