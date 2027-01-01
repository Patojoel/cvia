using CvIa.Application.Ai.Commands.CompleteAiJob;
using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Billing.Commands.DebitReservedCredits;
using CvIa.Application.Billing.Commands.RefundReservedCredits;
using CvIa.Application.Billing.Commands.ReserveCredits;
using CvIa.Application.Billing.Commands.SpendCredits;
using CvIa.Application.JobSearches;
using CvIa.Application.JobSearches.Commands.ObtainOffers;
using CvIa.Application.JobSearches.Commands.RequestElsewhereSearch;
using CvIa.Application.JobSearches.Commands.RequestJobSearchRanking;
using CvIa.Application.JobSearches.Commands.SaveJobSearchResults;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.Domain.Billing.Errors;
using CvIa.Domain.JobCatalog;
using CvIa.Domain.JobSearches;
using CvIa.Domain.JobSearches.Errors;
using CvIa.UnitTests.Cv;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.JobSearches;

/// <summary>UC-121 R8 : compléter ailleurs des offres prises dans notre base, au prix du total.</summary>
public sealed class ElsewhereTests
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
    private readonly InMemoryProviderBudgets _budgets = new();
    private readonly SequentialIdGenerator _ids = new();
    private readonly HandlersCommandDispatcher _commands = new();

    public ElsewhereTests()
    {
        _commands
            .Register(new SpendCreditsHandler(_accounts, _ids, _clock))
            .Register(new ReserveCreditsHandler(_accounts, _ids, _clock))
            .Register(new DebitReservedCreditsHandler(_accounts, _ids, _clock))
            .Register(new RefundReservedCreditsHandler(_accounts, _ids, _clock))
            .Register(new CompleteAiJobHandler(_jobs, _commands, _clock))
            .Register(new RequestAiJobHandler(_jobs, _commands, _ids, _clock));
        _accounts.Seed(User, 20);
        Budget(usedUsd: 0);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private void Budget(decimal usedUsd) =>
        _budgets.Save(ProviderBudget.Read(5m, usedUsd, Now.AddDays(20), Now), Ct);

    private async Task Obtained(int offers)
    {
        _postings.Available.AddRange(Enumerable.Range(0, offers).Select(_ => AnOffer.Open()));
        await new ObtainOffersHandler(
                _searches, _jobs, new FixedJobSearchCv(ACvDocument.Complete()), _postings, new FixedTradeNames(("comptable", "2411")),
                _obtained, _commands, _ids, _clock)
            .Handle(
                new ObtainOffersCommand(User, SearchId, "achat", new JobSearchQuery("Comptable", "", "CM", "fr", null) { Offers = offers }, IsElsewhere: false),
                Ct);
    }

    private Task<RequestElsewhereSearchResponse> Elsewhere(string key = "ailleurs", Guid? searchId = null) =>
        new RequestElsewhereSearchHandler(
                _searches, _jobs, new JobSearchAvailability(new FixedProviderUsage(), _budgets, _clock), _commands, _clock)
            .Handle(new RequestElsewhereSearchCommand(User, searchId ?? SearchId, key), Ct);

    private Task<SaveJobSearchResultsResponse> Save(Guid jobId, params JobPosting[] postings) =>
        new SaveJobSearchResultsHandler(
                _searches, _jobs, _obtained, new FixedJobSearchCv(ACvDocument.Complete()), _commands, _ids, _clock)
            .Handle(new SaveJobSearchResultsCommand(User, jobId, SearchId, postings), Ct);

    private static JobPosting Found(int n) => new(
        "Comptable", $"Ailleurs {n}", "Douala", "Tenir les comptes.", $"https://ailleurs.test/{n}", "ailleurs.test", new DateOnly(2027, 1, 9));

    private static JobPosting[] FoundMany(int count) => [.. Enumerable.Range(0, count).Select(Found)];

    [Theory]
    [InlineData(6, 2)]
    [InlineData(5, 2)]
    [InlineData(14, 3)]
    public async Task UC121_R8_elsewhere_reserves_what_is_missing_from_the_price_of_the_total(int given, int reserved)
    {
        await Obtained(given);
        var balance = _accounts.BalanceOf(User);

        var response = await Elsewhere();

        Assert.Equal(reserved, response.ReservedCredits);
        Assert.Equal(balance - reserved, _accounts.BalanceOf(User));
        var job = _jobs.Jobs.Single(j => j.Id == response.JobId);
        Assert.Equal(AiJobKinds.OffersSearch, job.Kind);
        Assert.Equal((response.JobId, JobSearchPurposes.Complete), (_searches.Tasks[^1].JobId, _searches.Tasks[^1].Purpose));
    }

    [Fact]
    public async Task UC121_R8_elsewhere_is_asked_once_and_the_same_demand_reserves_nothing_more()
    {
        await Obtained(6);
        var first = await Elsewhere();
        var balance = _accounts.BalanceOf(User);

        var again = await Elsewhere();

        Assert.Equal(first, again);
        await Assert.ThrowsAsync<JobSearchElsewhereDone>(() => Elsewhere("autre-cle"));
        await Save(first.JobId, Found(1));
        await Assert.ThrowsAsync<JobSearchElsewhereDone>(() => Elsewhere("encore"));
        Assert.Equal(balance + 1, _accounts.BalanceOf(User));
    }

    [Fact]
    public async Task UC121_R8_nothing_is_offered_when_the_maximum_price_would_be_zero()
    {
        await Obtained(9);

        await Assert.ThrowsAsync<JobSearchElsewhereDone>(() => Elsewhere());

        Assert.Equal(15, _accounts.BalanceOf(User));
    }

    [Fact]
    public async Task UC121_R8_the_key_of_the_purchase_and_the_search_of_another_reserve_nothing()
    {
        await Obtained(6);

        await Assert.ThrowsAsync<AiJobKeyReused>(() => Elsewhere("achat"));
        await Assert.ThrowsAsync<JobSearchNotFound>(() => Elsewhere(searchId: Guid.CreateVersion7()));

        Assert.Equal(17, _accounts.BalanceOf(User));
    }

    [Fact]
    public async Task UC121_R8_a_balance_too_low_for_the_maximum_price_reserves_nothing()
    {
        await Obtained(6);
        _accounts.Seed(User, 1);

        await Assert.ThrowsAsync<InsufficientCredits>(() => Elsewhere());

        Assert.DoesNotContain(_searches.Tasks, t => t.Purpose == JobSearchPurposes.Complete);
    }

    [Fact]
    public async Task UC121_R10_a_closed_budget_reserves_nothing()
    {
        await Obtained(6);
        Budget(usedUsd: 4.90m);

        await Assert.ThrowsAsync<JobSearchElsewhereClosed>(() => Elsewhere());

        Assert.Equal(17, _accounts.BalanceOf(User));
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(2, 1)]
    public async Task UC121_R13_three_empty_or_running_searches_of_the_day_close_elsewhere(int empty, int running)
    {
        await Obtained(6);
        _searches.Counts = new JobSearchCounts(3, empty, 20, running);

        await Assert.ThrowsAsync<JobSearchEmptyLimit>(() => Elsewhere());

        Assert.Equal(17, _accounts.BalanceOf(User));
    }

    [Fact]
    public async Task UC121_R13_completing_is_not_one_more_search_of_the_day_but_the_300_offers_hold()
    {
        await Obtained(6);
        _searches.Counts = new JobSearchCounts(10, 0, 300);

        await Assert.ThrowsAsync<JobSearchMonthlyLimit>(() => Elsewhere());

        _searches.Counts = new JobSearchCounts(10, 0, 60);
        Assert.Equal(2, (await Elsewhere()).ReservedCredits);
    }

    [Theory]
    // 6 données (3 crédits), 1 trouvée : 4 en tout.
    [InlineData(6, 1, 4)]
    // 5 données (3 crédits), 1 trouvée : le total reste à 3, rien n'est débité.
    [InlineData(5, 1, 3)]
    [InlineData(6, 4, 5)]
    [InlineData(6, 0, 3)]
    // Plus trouvé que demandé : on ne donne et on ne prend que ce qui manquait.
    [InlineData(6, 9, 5)]
    public async Task UC121_R8_the_final_price_is_the_one_of_the_total(int given, int found, int paid)
    {
        await Obtained(given);
        var job = (await Elsewhere()).JobId;

        if (found == 0)
        {
            await Assert.ThrowsAsync<NoJobFound>(() => Save(job));
            return;
        }

        await Save(job, FoundMany(found));

        Assert.Equal(20 - paid, _accounts.BalanceOf(User));
        Assert.Equal(Math.Min(given + found, 10), _searches.Results.Count);
        Assert.Equal(AiJobStatus.Succeeded, _jobs.Jobs.Single(j => j.Id == job).Status);
    }

    [Fact]
    public async Task UC121_R12_an_obtained_posting_is_neither_given_nor_paid_and_the_given_ones_are_kept()
    {
        await Obtained(6);
        var job = (await Elsewhere()).JobId;
        var seen = Found(1);
        var print = PostingFingerprint.Of("CM", seen.Title, seen.Company, seen.Location, seen.Text);
        await _obtained.AddMissing([new ObtainedPosting(User, print, Now)], Ct);
        var fresh = Found(2);

        await Save(job, seen, fresh, fresh with { Url = "https://copie.test/2" });

        Assert.Equal(["Ailleurs 2"], _searches.Results.Skip(6).Select(r => r.Result.Posting.Company));
        Assert.Contains(
            _obtained.Rows, r => r.Fingerprint == PostingFingerprint.Of("CM", fresh.Title, fresh.Company, fresh.Location, fresh.Text));
        Assert.Equal(16, _accounts.BalanceOf(User));
    }

    [Fact]
    public async Task UC121_R12_only_known_postings_found_is_nothing_found()
    {
        await Obtained(6);
        var job = (await Elsewhere()).JobId;
        var seen = Found(1);
        await _obtained.AddMissing(
            [new ObtainedPosting(User, PostingFingerprint.Of("CM", seen.Title, seen.Company, seen.Location, seen.Text), Now)], Ct);

        await Assert.ThrowsAsync<NoJobFound>(() => Save(job, seen));

        Assert.Equal(6, _searches.Results.Count);
    }

    [Fact]
    public async Task UC121_R6_saving_the_found_offers_asks_a_free_ranking_and_a_replay_writes_nothing()
    {
        await Obtained(6);
        var job = (await Elsewhere()).JobId;

        await Save(job, Found(1));
        var balance = _accounts.BalanceOf(User);
        await Save(job, Found(2));

        var ranking = _jobs.Jobs.Where(j => j.Kind == AiJobKinds.OffersRank).ToList();
        Assert.Equal(2, ranking.Count);
        Assert.All(ranking, j => Assert.Null(j.ReservationId));
        Assert.Equal(7, _searches.Results.Count);
        Assert.Equal(balance, _accounts.BalanceOf(User));
    }

    [Fact]
    public async Task UC121_R6_the_ranking_after_elsewhere_does_not_count_as_a_retry()
    {
        await Obtained(6);
        var job = (await Elsewhere()).JobId;
        await Save(job, Found(1));
        RequestJobSearchRankingHandler ranking = new(_searches, _jobs, _commands, _clock);

        for (var i = 1; i <= JobSearchRules.MaxRankingRetries; i++)
        {
            _jobs.Jobs.Single(j => j.Id == _searches.Tasks[^1].JobId).Fail(AiOutputRejected.ErrorCode, Now);
            await ranking.Handle(new RequestJobSearchRankingCommand(User, SearchId, $"tri-{i}"), Ct);
        }

        _jobs.Jobs.Single(j => j.Id == _searches.Tasks[^1].JobId).Fail(AiOutputRejected.ErrorCode, Now);
        await Assert.ThrowsAsync<JobSearchRankingLimit>(
            () => ranking.Handle(new RequestJobSearchRankingCommand(User, SearchId, "tri-4"), Ct));
    }
}