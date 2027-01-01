using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Billing.Commands.SpendCredits;
using CvIa.Application.JobSearches.Commands.ObtainOffers;
using CvIa.Application.JobSearches.Commands.RequestJobSearchRanking;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.Domain.Shared.Errors;
using CvIa.UnitTests.Cv;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.JobSearches;

public sealed class ObtainOffersTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid User = Guid.Parse("0193d5a0-0000-7000-8000-000000000001");
    private static readonly Guid SearchId = Guid.Parse("0193d5a0-0000-7000-8000-000000000002");

    private readonly FakeTimeProvider _clock = new(Now);
    private readonly InMemoryOpenPostings _postings = new("CM");
    private readonly InMemoryJobSearches _searches = new();
    private readonly InMemoryAiJobRepository _jobs = new();
    private readonly InMemoryCreditAccountRepository _accounts = new();
    private readonly InMemoryObtainedPostings _obtained = new();
    private readonly SequentialIdGenerator _ids = new();
    private readonly HandlersCommandDispatcher _commands = new();

    public ObtainOffersTests()
    {
        _commands
            .Register(new SpendCreditsHandler(_accounts, _ids, _clock))
            .Register(new RequestAiJobHandler(_jobs, _commands, _ids, _clock));
        _accounts.Seed(User, 20);
        _postings.Available.AddRange([AnOffer.Open(), AnOffer.Open(), AnOffer.Open()]);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static JobSearchQuery Query(int offers = 10) => new("Comptable", "", "CM", "fr", null) { Offers = offers };

    private Task<ObtainOffersResponse> Obtain(Guid? id = null, string key = "cle-1", int offers = 10) =>
        Obtain(new ObtainOffersCommand(User, id ?? SearchId, key, Query(offers), IsElsewhere: false), _postings);

    private Task<ObtainOffersResponse> Obtain(ObtainOffersCommand command, InMemoryOpenPostings postings) => new ObtainOffersHandler(
            _searches, _jobs, new FixedJobSearchCv(ACvDocument.Complete()), postings, new FixedTradeNames(("comptable", "2411")),
            _obtained, _commands, _ids, _clock)
        .Handle(command, Ct);

    [Fact]
    public async Task UC121_A3_the_postings_of_an_alert_are_the_only_ones_taken()
    {
        var wanted = _postings.Available[1];

        await Obtain(
            new ObtainOffersCommand(User, SearchId, "cle-1", Query(), IsElsewhere: false) { OnlyPostings = [wanted.Id] }, _postings);

        Assert.Single(_searches.Results);
        Assert.Equal(wanted.Fingerprints.Order(), _obtained.Rows.Select(r => r.Fingerprint).Order());
    }

    [Fact]
    public async Task UC121_A1_an_alert_purchase_never_goes_to_the_provider()
    {
        var command = new ObtainOffersCommand(User, SearchId, "cle-1", Query(), IsElsewhere: false) { OnlyPostings = [] };

        await Assert.ThrowsAsync<JobSearchNothingLeft>(() => Obtain(command, new InMemoryOpenPostings()));

        Assert.DoesNotContain(_commands.Sent, c => c.GetType().Name == "RequestJobSearchCommand");
        Assert.Equal(20, _accounts.BalanceOf(User));
    }

    [Fact]
    public async Task UC121_R5_the_price_follows_what_is_given_and_the_ranking_is_free()
    {
        var response = await Obtain();

        Assert.Equal((SearchId, ObtainOutcome.Given), (response.SearchId, response.Outcome));
        Assert.Equal(18, _accounts.BalanceOf(User));
        Assert.Equal(3, _searches.Results.Count);
        var job = Assert.Single(_jobs.Jobs);
        Assert.Equal((AiJobKinds.OffersRank, (Guid?)null), (job.Kind, job.ReservationId));
        Assert.Equal((job.Id, JobSearchPurposes.Rank), (Assert.Single(_searches.Tasks).JobId, _searches.Tasks[0].Purpose));
    }

    [Fact]
    public async Task UC121_R12_every_fingerprint_of_a_given_posting_is_kept()
    {
        await Obtain(offers: 2);

        Assert.Equal(
            _postings.Available.Take(2).SelectMany(p => p.Fingerprints).Order(),
            _obtained.Rows.Select(r => r.Fingerprint).Order());
    }

    [Fact]
    public async Task UC121_R13_a_posting_obtained_in_between_is_never_paid()
    {
        await _obtained.AddMissing([new ObtainedPosting(User, _postings.Available[0].Fingerprints[1], Now)], Ct);

        await Assert.ThrowsAsync<ConcurrencyConflictError>(() => Obtain());
    }

    [Fact]
    public async Task UC121_R13_the_same_demand_sent_again_gives_no_second_debit()
    {
        await Obtain();

        var again = await Obtain();

        Assert.Equal(ObtainOutcome.AlreadyDone, again.Outcome);
        Assert.Equal(18, _accounts.BalanceOf(User));
        await Assert.ThrowsAsync<AiJobKeyReused>(() => Obtain(offers: 2));
        await Assert.ThrowsAsync<AiJobKeyReused>(() => Obtain(Guid.CreateVersion7()));
        Assert.Equal(18, _accounts.BalanceOf(User));
    }

    [Fact]
    public async Task UC121_R13_nothing_left_to_give_debits_nothing()
    {
        _postings.Available.Clear();

        await Assert.ThrowsAsync<JobSearchNothingLeft>(() => Obtain());

        Assert.Empty(_searches.Searches);
        Assert.Equal(20, _accounts.BalanceOf(User));
    }

    [Fact]
    public async Task UC121_R3_a_balance_too_low_writes_nothing()
    {
        _accounts.Seed(User, 1);

        await Assert.ThrowsAsync<InsufficientCredits>(() => Obtain());

        Assert.Empty(_searches.Searches);
        Assert.Empty(_obtained.Rows);
    }

    [Fact]
    public async Task UC121_R14_the_eleventh_search_of_the_day_is_refused()
    {
        _searches.Counts = new JobSearchCounts(10, 0, 10);

        await Assert.ThrowsAsync<JobSearchDailyLimit>(() => Obtain());
        Assert.Equal(20, _accounts.BalanceOf(User));
    }

    [Fact]
    public async Task UC121_R14_the_thirty_days_limit_counts_the_offers_given()
    {
        _searches.Counts = new JobSearchCounts(0, 10, 298, EmptyInMonth: 20);

        await Obtain();

        // Il restait 2 offres sur 300 ; les recherches vides ne bloquent pas notre base.
        Assert.Equal((2, 19), (_searches.Results.Count, _accounts.BalanceOf(User)));
        _searches.Counts = new JobSearchCounts(0, 0, 300);
        await Assert.ThrowsAsync<JobSearchMonthlyLimit>(() => Obtain(Guid.CreateVersion7(), "cle-2"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public async Task UC121_R3_one_to_twenty_offers_can_be_asked(int offers) =>
        await Assert.ThrowsAsync<JobSearchInvalid>(() => Obtain(offers: offers));

    private Task<RequestJobSearchRankingResponse> RankAgain(string key, Guid? searchId = null) =>
        new RequestJobSearchRankingHandler(_searches, _jobs, _commands, _clock)
            .Handle(new RequestJobSearchRankingCommand(User, searchId ?? SearchId, key), Ct);

    private void FailLastRanking()
    {
        var job = _jobs.Jobs.Single(j => j.Id == _searches.Tasks[^1].JobId);
        job.Fail(AiOutputRejected.ErrorCode, _clock.GetUtcNow());
    }

    [Fact]
    public async Task UC121_R6_only_a_failed_ranking_is_asked_again_and_three_times_at_most()
    {
        await Obtain();
        await Assert.ThrowsAsync<JobSearchRankingDone>(() => RankAgain("tri-0"));

        for (var i = 1; i <= JobSearchRules.MaxRankingRetries; i++)
        {
            FailLastRanking();
            var asked = await RankAgain($"tri-{i}");
            Assert.Equal(asked.JobId, (await RankAgain($"tri-{i}")).JobId);
        }

        FailLastRanking();
        await Assert.ThrowsAsync<JobSearchRankingLimit>(() => RankAgain("tri-4"));
        await Assert.ThrowsAsync<JobSearchNotFound>(() => RankAgain("tri-5", Guid.CreateVersion7()));
        Assert.Equal(18, _accounts.BalanceOf(User));
    }
}