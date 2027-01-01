using CvIa.Application.JobSearches.Commands.BackfillObtained;
using CvIa.Application.JobSearches.Ports;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.UnitTests.Fakes;

namespace CvIa.UnitTests.JobSearches;

public sealed class BackfillObtainedTests
{
    private static readonly Guid User = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");

    private readonly InMemoryObtainedPostings _obtained = new();

    private static PastOffer Offer(int n, string country, string location) => new(
        Guid.Parse($"0193d5a0-0000-7000-8000-{n:D12}"), User, country,
        new JobPosting("Comptable", "Sawa Transit", location, "Tenir les comptes.", "https://exemple.test/1", "exemple.test", null),
        new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));

    private Task<BackfillObtainedResponse> Backfill(params PastOffer[] offers) =>
        new BackfillObtainedHandler(new FixedHistory(offers), _obtained)
            .Handle(new BackfillObtainedCommand(false, Guid.Empty), TestContext.Current.CancellationToken);

    [Fact]
    public async Task UC121_R12_a_past_offer_takes_the_country_of_its_search_and_is_taken_once()
    {
        var done = await Backfill(Offer(1, "CM", "Douala"));
        var again = await Backfill(Offer(1, "CM", "Douala"));

        Assert.Equal((null, 1, 0, 0), (done.Next, done.Added, done.Skipped, again.Added));
        Assert.Equal(
            PostingFingerprint.Of("CM", "Comptable", "Sawa Transit", "Douala", "Tenir les comptes."),
            Assert.Single(_obtained.Offers).Fingerprint);
    }

    [Fact]
    public async Task UC121_R12_an_offer_of_a_search_everywhere_takes_its_own_country_or_is_skipped_and_counted()
    {
        var done = await Backfill(Offer(1, "", "Montréal, Canada"), Offer(2, "", "Télétravail"));

        Assert.Equal((1, 1), (done.Added, done.Skipped));
        Assert.Equal(
            PostingFingerprint.Of("CA", "Comptable", "Sawa Transit", "Montréal, Canada", "Tenir les comptes."),
            Assert.Single(_obtained.Offers).Fingerprint);
    }

    private sealed class FixedHistory(IReadOnlyList<PastOffer> offers) : IObtainedHistory
    {
        public Task<IReadOnlyList<PastOffer>> Read(bool fromAlerts, Guid after, int take, CancellationToken cancellationToken) =>
            Task.FromResult(offers);
    }
}