using CvIa.Domain.Portfolios;
using CvIa.Domain.Portfolios.Errors;

namespace CvIa.UnitTests.Portfolios;

/// <summary>UC-110 R2, R3 : l'adresse d'un site.</summary>
public sealed class SiteAddressTests
{
    [Theory]
    [InlineData("ab")]
    [InlineData("-awa")]
    [InlineData("awa-")]
    [InlineData("awa--sall")]
    [InlineData("Awa")]
    [InlineData("awa sall")]
    [InlineData("éto")]
    [InlineData("awa/sall")]
    [InlineData("awa\n")]
    [InlineData("")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void UC110_R2_an_address_badly_written_is_refused(string address) =>
        Assert.Throws<PortfolioAddressInvalid>(() => SiteAddress.Read(address));

    [Theory]
    [InlineData("awa")]
    [InlineData("mireille-etoa-2")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void UC110_R2_a_well_written_address_is_kept(string address) => Assert.Equal(address, SiteAddress.Read(address));

    [Theory]
    [InlineData("admin")]
    [InlineData("aide")]
    [InlineData("support")]
    [InlineData("cvia")]
    [InlineData("paiement")]
    [InlineData("support-paiement")]
    [InlineData("cv-ia-support")]
    [InlineData("cvia-awa")]
    [InlineData("equipe-cvia2026")]
    [InlineData("awa-cv-ia")]
    [InlineData("admin-2")]
    [InlineData("service-client")]
    [InlineData("notchpay")]
    [InlineData("notch-pay-aide")]
    public void UC110_R3_a_reserved_name_answers_like_a_taken_one(string address) =>
        Assert.Throws<PortfolioAddressTaken>(() => SiteAddress.Read(address));

    [Theory]
    [InlineData("marc-viard")]
    [InlineData("aide-comptable-awa")]
    [InlineData("awa-service-traiteur")]
    [InlineData("cv-iannick")]
    public void UC110_R3_a_real_name_or_job_that_looks_like_a_reserved_one_passes(string address) =>
        Assert.Equal(address, SiteAddress.Read(address));

    [Theory]
    [InlineData("admin")]
    [InlineData("contact")]
    [InlineData("cv-ia-support")]
    public void UC110_R3_nothing_is_proposed_from_a_reserved_name(string address) => Assert.Empty(SiteAddress.Candidates(address));

    [Theory]
    [InlineData("Mireille Etoa", "mireille-etoa")]
    [InlineData("Éto'o Paul", "etoo-paul")]
    [InlineData("  Œuvre & Lætitia N’Gono  ", "oeuvre-laetitia-ngono")]
    [InlineData("Jean-Baptiste de la Fontaine Ndjock Essomba Mballa", "jean-baptiste-de-la-fontaine-ndjock-esso")]
    [InlineData("Al", "")]
    [InlineData("王小明", "")]
    [InlineData("", "")]
    public void UC110_R2_a_name_gives_an_address(string name, string address) => Assert.Equal(address, SiteAddress.Propose(name));

    [Fact]
    public void UC110_R3_the_next_free_ones_are_numbered_within_40_characters()
    {
        Assert.Equal(["mireille-etoa", "mireille-etoa-2", "mireille-etoa-3"], SiteAddress.Candidates("mireille-etoa").Take(3));
        Assert.Equal(new string('a', 37) + "-2", SiteAddress.Candidates(new string('a', 37) + "-bb").ElementAt(1));
        Assert.Empty(SiteAddress.Candidates(""));
    }
}