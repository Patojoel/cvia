using CvIa.Application.JobCatalog.Night;
using CvIa.Domain.Ai.Errors;

namespace CvIa.UnitTests.JobCatalog;

/// <summary>UC-120 R14 : le plafond d'appels à l'IA d'une nuit.</summary>
public sealed class NightAiBudgetTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly Guid Source = Guid.CreateVersion7();

    private int _calls;

    private static NightAiBudget Budget(int readings) => NightAiBudget.Of(readings, new NightAiCalls(0, 0), sources: 1);

    private Task<int> Answer(CancellationToken cancellationToken) => Task.FromResult(++_calls);

    private Task<int> Fail(CancellationToken cancellationToken)
    {
        _calls++;
        throw new AiUnavailable();
    }

    [Fact]
    public async Task UC120_R14_no_call_is_made_beyond_the_cap_and_a_failed_call_counts()
    {
        using var budget = Budget(2);

        await Assert.ThrowsAsync<AiUnavailable>(() => budget.Read(Source, Fail, Ct));
        await budget.Read(Source, Answer, Ct);
        await Assert.ThrowsAsync<AiUnavailable>(() => budget.Read(Source, Answer, Ct));

        Assert.Equal(2, _calls);
    }

    [Fact]
    public async Task UC120_R14_three_failures_in_a_row_stop_the_calls_and_a_success_starts_again()
    {
        using var budget = Budget(100);

        await Assert.ThrowsAsync<AiUnavailable>(() => budget.Read(Source, Fail, Ct));
        await Assert.ThrowsAsync<AiUnavailable>(() => budget.Read(Source, Fail, Ct));
        await budget.Read(Source, Answer, Ct);
        for (var i = 0; i < 4; i++)
        {
            await Assert.ThrowsAsync<AiUnavailable>(() => budget.Read(Source, Fail, Ct));
        }

        Assert.Equal(6, _calls);
    }

    [Theory]
    [InlineData(300, 10, 60)]
    [InlineData(300, 3, 100)]
    [InlineData(300, 1, 300)]
    [InlineData(300, 0, 300)]
    [InlineData(40, 10, 40)]
    public async Task UC120_R14_one_source_takes_its_share_only(int cap, int sources, int expected)
    {
        using var budget = NightAiBudget.Of(cap, new NightAiCalls(0, 0), sources);
        for (var i = 0; i < expected; i++)
        {
            await budget.Read(Source, Answer, Ct);
        }

        await Assert.ThrowsAsync<AiUnavailable>(() => budget.Read(Source, Answer, Ct));
        if (expected < cap)
        {
            await budget.Read(Guid.CreateVersion7(), Answer, Ct);
        }

        Assert.Equal(expected < cap ? expected + 1 : expected, _calls);
    }

    [Fact]
    public async Task UC120_R14_the_titles_have_their_own_calls_and_those_already_made_tonight_count()
    {
        using var budget = NightAiBudget.Of(5, new NightAiCalls(5, NightAiBudget.MaxClassifications - 1), sources: 1);

        await Assert.ThrowsAsync<AiUnavailable>(() => budget.Read(Source, Answer, Ct));
        await budget.Classify(Answer, Ct);
        await Assert.ThrowsAsync<AiUnavailable>(() => budget.Classify(Answer, Ct));

        Assert.Equal(1, _calls);
    }

    [Fact]
    public async Task UC120_R14_two_calls_run_at_once_at_most()
    {
        using var budget = Budget(100);
        var release = new TaskCompletionSource<int>();
        var running = 0;
        Task<int> Slow(CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref running);
            return release.Task;
        }

        var calls = Enumerable.Range(0, 5).Select(_ => budget.Read(Source, Slow, Ct)).ToList();

        Assert.Equal(2, running);
        release.SetResult(1);
        await Task.WhenAll(calls);
        Assert.Equal(5, running);
    }
}