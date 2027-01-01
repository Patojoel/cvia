using CvIa.Application.JobAlerts.Commands.GiveAlertOffers;
using CvIa.Domain.Cv;
using CvIa.Domain.JobAlerts;
using CvIa.Domain.JobSearches;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.JobAlerts;

/// <summary>UC-121 A3 : les offres gratuites d'un jour. Annonces fictives.</summary>
public sealed class AlertGiftTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid User = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");
    private static readonly Guid AlertId = Guid.Parse("0193d5a0-0000-7000-8000-000000000002");

    private readonly FakeTimeProvider _clock = new(Now);
    private readonly InMemoryJobAlerts _alerts = new();
    private readonly InMemoryJobAlertOffers _offers = new();
    private readonly InMemoryObtainedPostings _obtained = new();

    public AlertGiftTests() => _alerts.Rows.Add(JobAlert.Create(
        AlertId, User, new JobAlertCriteria("Comptable", "", "", OfferFitLevels.Close), existing: 0, Now));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UC121_A3_three_offers_a_day_at_most_and_the_next_day_three_again()
    {
        Assert.Equal(3, await Give(Candidates(1, 5)));
        Assert.Equal(0, await Give(Candidates(6, 5)));

        _clock.Advance(TimeSpan.FromDays(1));

        Assert.Equal(3, await Give(Candidates(11, 5)));
        Assert.Equal((6, 6), (_offers.Rows.Count, _obtained.Rows.Count));
    }

    [Fact]
    public async Task UC121_R12_a_posting_obtained_during_the_ranking_is_not_given_again()
    {
        await _obtained.AddMissing([new ObtainedPosting(User, "annonce-1", Now)], Ct);

        Assert.Equal(1, await Give(Candidates(1, 2)));

        Assert.Equal("annonce-2", Assert.Single(_offers.Rows).Posting.Title);
    }

    [Fact]
    public async Task UC103_an_alert_deleted_during_the_ranking_receives_nothing()
    {
        _alerts.Rows.Clear();

        Assert.Equal(0, await Give(Candidates(1, 3)));
        Assert.Empty(_obtained.Rows);
    }

    private static List<AlertCandidate> Candidates(int from, int count) =>
    [
        .. Enumerable.Range(from, count).Select(n => new AlertCandidate(
            AlertId,
            new JobPosting($"annonce-{n}", "Sawa", "Douala", "", "", "", PostedOn: null),
            [$"annonce-{n}"],
            Copies: null,
            OfferFitLevels.Close)),
    ];

    private async Task<int> Give(List<AlertCandidate> candidates) =>
        (await new GiveAlertOffersHandler(_alerts, _offers, new InMemoryJobSearches(), _obtained, new SequentialIdGenerator(), _clock)
            .Handle(new GiveAlertOffersCommand(User, candidates), Ct)).Given;
}