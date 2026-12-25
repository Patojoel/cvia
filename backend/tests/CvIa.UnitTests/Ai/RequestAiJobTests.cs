using CvIa.Application.Ai.Commands.RequestAiJob;
using CvIa.Application.Billing.Commands.ReserveCredits;
using CvIa.Domain.Ai;
using CvIa.Domain.Ai.Errors;
using CvIa.UnitTests.Fakes;

using Microsoft.Extensions.Time.Testing;

namespace CvIa.UnitTests.Ai;

/// <summary>
/// Une tâche refusée par nos contrôles est remboursée alors qu'elle a coûté des appels IA : après dix refus en 24 h, les tâches payantes
/// du compte attendent le lendemain.
/// </summary>
public sealed class RequestAiJobTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.CreateVersion7();
    private static readonly CancellationToken None = CancellationToken.None;

    private readonly InMemoryAiJobRepository _jobs = new();
    private readonly RecordingCommandDispatcher _commands = new() { Answer = _ => new ReserveCreditsResponse(Guid.CreateVersion7(), 3, 7) };

    private RequestAiJobHandler Handler => new(_jobs, _commands, new SequentialIdGenerator(), new FakeTimeProvider(Now));

    private static RequestAiJobCommand Request(int credits, Guid? userId = null) =>
        new(userId ?? UserId, AiJobKinds.CvTailor, credits, "key-new", new AiJobInput("application/json", [1]));

    private static IEnumerable<AiJob> Ended(int count, string errorCode, DateTimeOffset at) =>
        Enumerable.Range(0, count).Select(i =>
        {
            var job = AiJob.Request(Guid.CreateVersion7(), UserId, AiJobKinds.CvTailor, Guid.CreateVersion7(), $"{errorCode}-{at.Ticks}-{i}", at);
            job.Fail(errorCode, at);
            return job;
        });

    [Fact]
    public async Task The_eleventh_paid_job_after_ten_rejected_ones_in_a_day_is_refused_and_reserves_nothing()
    {
        _jobs.Has(Ended(10, AiOutputRejected.ErrorCode, Now.AddHours(-23)));

        await Assert.ThrowsAsync<AiJobTooManyRejections>(() => Handler.Handle(Request(credits: 3), None));

        Assert.Empty(_commands.Sent);
        Assert.Equal(10, _jobs.Jobs.Count);
    }

    [Fact]
    public async Task Nine_rejected_jobs_older_rejections_and_other_failures_do_not_block()
    {
        _jobs.Has(Ended(9, AiOutputRejected.ErrorCode, Now.AddHours(-23)));
        _jobs.Has(Ended(5, AiOutputRejected.ErrorCode, Now.AddHours(-25)));
        _jobs.Has(Ended(5, "AI_FAILED", Now.AddHours(-1)));

        var response = await Handler.Handle(Request(credits: 3), None);

        Assert.Contains(_jobs.Jobs, job => job.Id == response.JobId && job.Status == AiJobStatus.Pending);
    }

    [Fact]
    public async Task The_limit_is_per_account_and_leaves_the_free_jobs_alone()
    {
        _jobs.Has(Ended(10, AiOutputRejected.ErrorCode, Now.AddHours(-1)));

        _ = await Handler.Handle(Request(credits: 3, userId: Guid.CreateVersion7()), None);
        _ = await Handler.Handle(Request(credits: 0), None);

        Assert.Single(_commands.Sent);
    }
}