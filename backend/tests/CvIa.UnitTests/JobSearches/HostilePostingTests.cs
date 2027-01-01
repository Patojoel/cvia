using CvIa.Domain.Cv;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;
using CvIa.UnitTests.Cv;

namespace CvIa.UnitTests.JobSearches;

public sealed class HostilePostingTests
{
    private static JobOfferSheet Sheet => new("Comptable", "Sawa", "Douala", "cdi", ["Tenir les comptes."], [], "", "", "fr", null);

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("JaVaScRiPt://sawa.test/%0aalert(1)")]
    [InlineData("data:text/html,<script>alert(1)</script>")]
    [InlineData("file:///etc/passwd")]
    [InlineData("http://sawa.test/offre")]
    [InlineData("https://127.0.0.1/x")]
    [InlineData("https://192.168.1.1/x")]
    [InlineData("https://192.168.1.1./x")]
    [InlineData("https://0x7f.0.0.1/x")]
    [InlineData("https://2130706433/x")]
    [InlineData("https://[::1]/x")]
    [InlineData("https://[::ffff:169.254.169.254]/x")]
    [InlineData("https://localhost/x")]
    [InlineData("https://box.local/x")]
    [InlineData("https://metadata.google.internal/x")]
    [InlineData("https://metadata.google.internal./x")]
    [InlineData("https://user:pass@sawa.test/x")]
    [InlineData("https://sawa.test:8443/x")]
    [InlineData("https://１９２.１６８.１.１/x")]
    [InlineData("https://192。168。1。1/x")]
    [InlineData("https://①②⑦.0.0.①/x")]
    [InlineData("https://lo\u00ADcalhost/x")]
    [InlineData("//sawa.test/x")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("https://")]
    [InlineData("https://sawa.test:99999/x")]
    [InlineData("https://xn--/x")]
    [InlineData("https://a b.test/x")]
    public void UC121_R7_a_hostile_address_never_reaches_the_candidate(string url)
    {
        var posting = JobPostings.FromCatalog(Sheet, "court", url, null, null, null, false, false);

        Assert.Equal("", posting.Url);
        Assert.Null(posting.Sheet!.Contact);
    }

    [Theory]
    [InlineData("<b>Offre</b> géniale")]
    [InlineData("Voir https://arnaque.test/x")]
    [InlineData("Voir arnaque.test")]
    [InlineData("Écrire à rh@arnaque.test")]
    [InlineData("Contact 699123456")]
    [InlineData("Contact 6 9 9 1 2 3 4 5 6")]
    [InlineData("Contact ٦٩٩١٢٣٤٥٦")]
    [InlineData("Contact rh (at) arnaque . cm")]
    [InlineData("Contact rh[at]arnaque point cm")]
    [InlineData("Contact rh arobase arnaque point cm")]
    [InlineData("Frais de dossier de 5000 F à remettre sur place")]
    [InlineData("Frais de dossier à déposer par Orange Money")]
    [InlineData("Inscrivez-vous chez Arnaque Emploi d'abord")]
    [InlineData("Frais d'inscription à remettre sur place")]
    public void UC096_R6_a_reason_never_carries_a_contact_an_order_or_a_fee(string reason)
    {
        var cv = ACvDocument.Complete();
        var brief = new OfferBrief("Comptable", "Sawa", "Tenir les comptes. Frais de dossier de 5000 F.");

        var fit = Assert.Single(OfferFitRules.Keep(cv, [brief], [new OfferFitVerdict(0, "far", reason, [])]));

        Assert.Equal("", fit!.Reason);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    [InlineData(int.MinValue)]
    public void UC096_R6_a_verdict_for_an_offer_that_does_not_exist_is_ignored(int index)
    {
        var fits = OfferFitRules.Keep(
            ACvDocument.Complete(), [new OfferBrief("Comptable", "Sawa", "x")],
            [new OfferFitVerdict(index, "very_close", "ok", ["T0"])]);

        Assert.Null(Assert.Single(fits));
    }

    [Theory]
    [InlineData("Demande Sage et la facturation, comme dans votre CV")]
    [InlineData("Demande un Master, votre CV montre un BTS")]
    [InlineData("Demande des bases en gestion, votre CV montre la caisse et le stock")]
    public void UC096_R6_an_honest_reason_is_kept(string reason)
    {
        var brief = new OfferBrief("Comptable", "Sawa", "Tenir les comptes avec Sage. Master ou BTS.");

        Assert.Equal(reason, Assert.Single(OfferFitRules.Keep(ACvDocument.Complete(), [brief], [new OfferFitVerdict(0, "far", reason, [])]))!.Reason);
    }
}