using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobOffers;
using CvIa.Domain.JobSearches;

namespace CvIa.UnitTests.JobSearches;

/// <summary>Une annonce de notre base, telle que la lecture la rend.</summary>
internal static class AnOffer
{
    private static readonly string Body = new('a', 400);

    public static OpenPosting Open(string? email = "rh@sawa.test", string? phone = null, string? url = "https://sawa.test/offres/1", string? body = null)
    {
        var id = Guid.CreateVersion7();
        return new OpenPosting(
            id, new DateOnly(2027, 1, 9), false, false, Sheet(), body ?? Body, null, email, phone, url, [$"empreinte-{id}", $"autre-{id}"]);
    }

    public static JobPosting Posting() => JobPostings.FromCatalog(
        Sheet(), Body, "https://sawa.test/offres/1", "rh@sawa.test", null, new DateOnly(2027, 1, 9), false, false);

    public static JobOfferSheet Sheet() => new("Comptable", "Sawa", "Douala", "CDI", ["Tenir les comptes."], [], "", "", "fr", null);
}