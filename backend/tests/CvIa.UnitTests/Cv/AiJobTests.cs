using CvIa.Domain.Ai;

namespace CvIa.UnitTests.Cv;

/// <summary>Une tâche IA se termine une fois ; son statut se déduit de sa fin.</summary>
public sealed class AiJobTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 10, 0, 0, TimeSpan.Zero);

    private static AiJob AJob() =>
        AiJob.Request(Guid.CreateVersion7(), Guid.CreateVersion7(), AiJobKinds.CvImport, Guid.CreateVersion7(), "key-1", Now);

    [Fact]
    public void A_new_job_is_pending()
    {
        var job = AJob();

        Assert.True(job.IsNewJob);
        Assert.Equal(AiJobStatus.Pending, job.Status);
    }

    [Fact]
    public void A_job_succeeds_once_and_a_replay_changes_nothing()
    {
        var job = AJob();

        Assert.True(job.Succeed(Now));
        Assert.False(job.Succeed(Now.AddSeconds(1)));
        Assert.False(job.Fail("AI_FAILED", Now.AddSeconds(2)));
        Assert.Equal(AiJobStatus.Succeeded, job.Status);
    }

    [Fact]
    public void A_failed_job_keeps_its_error_code()
    {
        var job = AJob();

        Assert.True(job.Fail("GLOBAL_CV_EXISTS", Now));

        Assert.Equal(AiJobStatus.Failed, job.Status);
        Assert.Equal("GLOBAL_CV_EXISTS", job.Completion!.ErrorCode);
    }
}