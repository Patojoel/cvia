using CvIa.Domain.Ai;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;

namespace CvIa.Infrastructure.Ai.Persistence;

/// <summary>
/// Une tâche et son entrée s'insèrent ensemble ; sa fin s'insère une fois (clé = la tâche : une deuxième fin est refusée par la base)
/// et son entrée s'efface dans la même transaction.
/// </summary>
internal sealed class EfAiJobRepository(CvIaDbContext db) : IAiJobRepository
{
    public async Task<AiJob?> Find(Guid userId, Guid jobId, CancellationToken cancellationToken)
    {
        var job = await db.AiJobs.AsNoTracking().SingleOrDefaultAsync(j => j.UserId == userId && j.Id == jobId, cancellationToken);
        return job is null ? null : await Restore(job, cancellationToken);
    }

    public async Task<AiJob?> FindByKey(Guid userId, string idempotencyKey, CancellationToken cancellationToken)
    {
        var job = await db.AiJobs.AsNoTracking()
            .SingleOrDefaultAsync(j => j.UserId == userId && j.IdempotencyKey == idempotencyKey, cancellationToken);
        return job is null ? null : await Restore(job, cancellationToken);
    }

    public Task<int> CountSince(Guid userId, string kind, DateTimeOffset since, CancellationToken cancellationToken) =>
        db.AiJobs.CountAsync(j => j.UserId == userId && j.Kind == kind && j.RequestedAt >= since, cancellationToken);

    public Task<int> CountFailedSince(Guid userId, string errorCode, DateTimeOffset since, CancellationToken cancellationToken) =>
        db.AiJobCompletedSteps.CountAsync(s => s.UserId == userId && s.ErrorCode == errorCode && s.CompletedAt >= since, cancellationToken);

    public async Task<AiJobInput?> FindInput(Guid userId, Guid jobId, CancellationToken cancellationToken)
    {
        var input = await db.AiJobInputs.AsNoTracking()
            .SingleOrDefaultAsync(i => i.UserId == userId && i.JobId == jobId, cancellationToken);
        return input is null ? null : new AiJobInput(input.ContentType, input.Content);
    }

    public async Task Save(AiJob job, AiJobInput? input, CancellationToken cancellationToken)
    {
        if (job.IsNewJob)
        {
            db.AiJobs.Add(new AiJobRecord
            {
                Id = job.Id,
                UserId = job.UserId,
                Kind = job.Kind,
                ReservationId = job.ReservationId,
                IdempotencyKey = job.IdempotencyKey,
                RequestedAt = job.RequestedAt,
            });
            if (input is not null)
            {
                db.AiJobInputs.Add(new AiJobInputRecord { JobId = job.Id, UserId = job.UserId, ContentType = input.ContentType, Content = input.Content });
            }
        }

        if (job.NewCompletion is { } completion)
        {
            db.AiJobCompletedSteps.Add(new AiJobCompletedStepRecord
            {
                JobId = job.Id,
                UserId = job.UserId,
                Outcome = completion.Outcome == AiJobOutcome.Succeeded
                    ? AiJobCompletedStepRecordConfiguration.Succeeded
                    : AiJobCompletedStepRecordConfiguration.Failed,
                ErrorCode = completion.ErrorCode,
                CompletedAt = completion.CompletedAt,
            });
            await db.AiJobInputs.Where(i => i.JobId == job.Id && i.UserId == job.UserId).ExecuteDeleteAsync(cancellationToken);
        }
    }

    private async Task<AiJob> Restore(AiJobRecord job, CancellationToken cancellationToken)
    {
        var step = await db.AiJobCompletedSteps.AsNoTracking()
            .SingleOrDefaultAsync(s => s.JobId == job.Id && s.UserId == job.UserId, cancellationToken);
        var completion = step is null
            ? null
            : new AiJobCompletion(
                step.Outcome == AiJobCompletedStepRecordConfiguration.Succeeded ? AiJobOutcome.Succeeded : AiJobOutcome.Failed,
                step.ErrorCode,
                step.CompletedAt);
        return AiJob.Restore(job.Id, job.UserId, job.Kind, job.ReservationId, job.IdempotencyKey, job.RequestedAt, completion);
    }
}