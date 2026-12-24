using CvIa.Domain.JobOffers;

namespace CvIa.UnitTests.JobOffers;

/// <summary>UC-090 R5 : un contact n'est gardé que s'il est écrit dans l'annonce.</summary>
public sealed class JobOfferContactTests
{
    private const string Text = "Envoyez votre CV à Recrutement@Sotrac.cm ou par WhatsApp au +237 6 99 00 00 00.";

    [Fact]
    public void A_contact_written_in_the_offer_is_kept_and_normalised()
    {
        var contact = JobOfferContacts.Keep(new JobOfferContact("Recrutement@sotrac.cm", "+237 699 00 00 00", ""), Text, "https://sotrac.cm/jobs");

        Assert.Equal(new JobOfferContact("recrutement@sotrac.cm", "+237699000000", "https://sotrac.cm/jobs"), contact);
    }

    [Fact]
    public void A_contact_invented_by_the_reader_is_dropped()
    {
        Assert.Null(JobOfferContacts.Keep(new JobOfferContact("rh@sotrac.cm", "+237 677 11 22 33", ""), Text, null));
        Assert.Null(JobOfferContacts.Keep(null, Text, null));
        Assert.Null(JobOfferContacts.Keep(new JobOfferContact("pas une adresse", "12", ""), null, null));
    }

    [Theory]
    [InlineData("ment@sotrac.cm", "", "Écrivez à recrutement@sotrac.cm")]
    [InlineData("rh@sotrac.cm", "", "Écrivez à rh@sotrac.cm.fr")]
    [InlineData("", "12345678", "Réf. 1234, loyer 5678")]
    public void Part_of_another_contact_is_not_a_contact(string email, string phone, string text) =>
        Assert.Null(JobOfferContacts.Keep(new JobOfferContact(email, phone, ""), text, null));

    [Fact]
    public void Correcting_the_sheet_keeps_its_contact()
    {
        var contact = new JobOfferContact("rh@sotrac.cm", "", "");
        var sheet = new JobOfferSheet("Comptable", "Sotrac", "", "", [], [], "", "", "fr", null);
        var offer = JobOffer.Submit(
            Guid.CreateVersion7(), Guid.CreateVersion7(), JobOfferSource.Text, Guid.CreateVersion7(), DateTimeOffset.UnixEpoch, sheet with { Contact = contact });

        offer.Correct(sheet with { Title = "Comptable senior" });

        Assert.Equal("Comptable senior", offer.Sheet!.Title);
        Assert.Equal(contact, offer.Sheet.Contact);
    }
}