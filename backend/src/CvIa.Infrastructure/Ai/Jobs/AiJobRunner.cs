using CvIa.Application.Ai;
using CvIa.Application.Ai.Commands.FailAiJob;
using CvIa.Application.Ai.Ports;
using CvIa.Application.Shared;
using CvIa.Domain.Ai;
using CvIa.Domain.Shared.Errors;
using CvIa.Infrastructure.Shared.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CvIa.Infrastructure.Ai.Jobs;

/// <summary>
/// Un tour du worker (backend/CLAUDE.md I.6) : chaque tâche sans fin passe par l'exécuteur de son genre, avec une nouvelle tentative ;
/// après le dernier essai, ou sur un refus métier (ex. <c>GLOBAL_CV_EXISTS</c>), elle échoue et ses crédits reviennent.
/// </summary>
internal sealed partial class AiJobRunner(
    IServiceScopeFactory scopes, AiCallContext callers, IActivePrompts prompts, IOptions<AiJobOptions> options, ILogger<AiJobRunner> logger)
{
    /// <summary>Deux, pour que la lettre demandée avec son CV (UC-062 R2) passe dans le même tour.</summary>
    private const int PerAccount = 2;

    /// <summary>
    /// Un tour : les comptes sont servis en même temps (<see cref="AiJobOptions.AccountsAtOnce"/>), les tâches d'un compte l'une après l'autre.
    /// Rend le nombre de tâches terminées. <paramref name="queue"/> : les tâches de cette file seulement, ou toutes.
    /// </summary>
    public async Task<int> RunOnce(CancellationToken cancellationToken, AiJobQueue? queue = null)
    {
        var pending = await PendingJobs(queue, cancellationToken);
        var done = 0;
        await Parallel.ForEachAsync(
            pending.GroupBy(job => job.UserId),
            new ParallelOptions { MaxDegreeOfParallelism = options.Value.AccountsAtOnce, CancellationToken = cancellationToken },
            async (jobs, ct) => Interlocked.Add(ref done, await RunIsolated(jobs, ct)));
        return done;
    }

    /// <summary>Une panne (base injoignable en notant un échec) reste à ce compte : ses tâches repassent au tour suivant, les autres continuent.</summary>
    private async Task<int> RunIsolated(IEnumerable<(Guid JobId, Guid UserId)> pending, CancellationToken cancellationToken)
    {
        try
        {
            return await RunInOrder(pending, cancellationToken);
        }
        catch (Exception error) when (error is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogAttemptFailed(logger, 1, error.GetType().Name);
            return 0;
        }
    }

    private async Task<int> RunInOrder(IEnumerable<(Guid JobId, Guid UserId)> pending, CancellationToken cancellationToken)
    {
        var done = 0;
        var deferred = new List<(Guid JobId, Guid UserId)>();
        foreach (var (jobId, userId) in pending)
        {
            switch (await Run(jobId, userId, cancellationToken))
            {
                case Outcome.Done:
                    done++;
                    break;
                case Outcome.Deferred:
                    deferred.Add((jobId, userId));
                    break;
            }
        }

        // UC-062 R2 : une tâche qui attendait une autre tâche de ce tour (la lettre et son CV) repasse une fois, tout de suite.
        foreach (var (jobId, userId) in deferred)
        {
            done += await Run(jobId, userId, cancellationToken) == Outcome.Done ? 1 : 0;
        }

        return done;
    }

    private enum Outcome
    {
        Done,
        Skipped,
        Deferred,
    }

    private async Task<Outcome> Run(Guid jobId, Guid userId, CancellationToken cancellationToken)
    {
        string errorCode = "AI_FAILED";
        // UC-082 : les appels de la tâche, tentatives comprises, forment une seule action de ce compte.
        // UC-084 R3 : et gardent les versions de consignes du début de la tâche.
        using var caller = callers.For(userId, jobId, await prompts.Snapshot(cancellationToken));
        // Un incident avant l'appel laisse un second essai ; l'exécuteur dit ensuite s'il en veut un.
        var attempts = 2;
        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var jobs = scope.ServiceProvider.GetRequiredService<IAiJobRepository>();
                var job = await jobs.Find(userId, jobId, cancellationToken);
                if (job is null || job.Status != AiJobStatus.Pending)
                {
                    return Outcome.Skipped;
                }

                var input = await jobs.FindInput(userId, jobId, cancellationToken);
                var executor = scope.ServiceProvider.GetServices<IAiJobExecutor>().SingleOrDefault(e => e.Kind == job.Kind);
                if (input is null || executor is null)
                {
                    errorCode = "AI_JOB_UNREADABLE";
                    break;
                }

                attempts = Math.Max(attempt, executor.Attempts);
                await executor.Run(job, input, cancellationToken);
                return Outcome.Done;
            }
            catch (AiJobDeferredException)
            {
                // Elle attend une autre tâche (UC-062 R2) : ni échec ni tentative, elle repasse plus tard.
                return Outcome.Deferred;
            }
            catch (DomainError refusal) when (refusal is BusinessRuleViolation or NotFoundError or (ConflictError and not ConcurrencyConflictError))
            {
                // Un refus métier ne change pas en réessayant ; une écriture simultanée, si.
                errorCode = refusal.Code;
                break;
            }
            catch (DomainError unavailable)
            {
                errorCode = unavailable.Code;
                LogAttemptFailed(logger, attempt, unavailable.Code);
            }
            // Une base qui ne répond pas annule aussi l'écriture : seul l'arrêt du service laisse la tâche en cours.
            catch (Exception error) when (!cancellationToken.IsCancellationRequested)
            {
                errorCode = "AI_FAILED";
                LogAttemptFailed(logger, attempt, error.GetType().Name);
            }
        }

        await using var failScope = scopes.CreateAsyncScope();
        await failScope.ServiceProvider.GetRequiredService<ICommandDispatcher>()
            .Send(new FailAiJobCommand(userId, jobId, errorCode), cancellationToken);
        return Outcome.Done;
    }

    /// <summary>
    /// Les tâches payées d'abord, puis les plus anciennes, <see cref="PerAccount"/> par compte au plus : un compte qui en demande beaucoup ne
    /// retarde que lui.
    /// </summary>
    private async Task<List<(Guid JobId, Guid UserId)>> PendingJobs(AiJobQueue? queue, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        var limit = queue == AiJobQueue.Trial ? 1 : options.Value.BatchSize;
        // La file ordinaire, et « toutes », se disent par ce qu'elles écartent.
        string[] kinds = queue switch
        {
            AiJobQueue.Usual => [.. AiJobKinds.Slow, AiJobKinds.SourceTrial],
            AiJobQueue.Slow => [.. AiJobKinds.Slow],
            AiJobQueue.Trial => [AiJobKinds.SourceTrial],
            _ => [],
        };
        var isListed = queue is AiJobQueue.Slow or AiJobQueue.Trial;
        // Tâche de fond, tous comptes : aucun filtre user_id, rien n'en sort vers un client.
        var rows = await db.Database.SqlQuery<PendingRow>($"""
            SELECT p.id AS id, p.user_id AS user_id
            FROM (
                SELECT j.id, j.user_id, j.requested_at, (j.reservation_id IS NULL) AS is_free,
                       row_number() OVER (PARTITION BY j.user_id ORDER BY (j.reservation_id IS NULL), j.requested_at, j.id) AS turn
                FROM ai_jobs j
                WHERE NOT EXISTS (SELECT 1 FROM ai_job_completed_steps s WHERE s.job_id = j.id)
                  AND (j.kind = ANY({kinds})) = {isListed}
            ) p
            WHERE p.turn <= {PerAccount}
            ORDER BY p.is_free, p.requested_at, p.id
            LIMIT {limit}
            """).ToListAsync(cancellationToken);
        return rows.Select(r => (r.Id, r.UserId)).ToList();
    }

    private sealed class PendingRow
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
    }

    // Ni contenu, ni identifiant : seulement le numéro de tentative et la nature de l'erreur.
    [LoggerMessage(Level = LogLevel.Warning, Message = "Tâche IA : tentative {Attempt} en échec ({ErrorType})")]
    private static partial void LogAttemptFailed(ILogger logger, int attempt, string errorType);
}