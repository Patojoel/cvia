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
/// après le deuxième échec, ou sur un refus métier (ex. <c>GLOBAL_CV_EXISTS</c>), elle échoue et ses crédits reviennent.
/// </summary>
internal sealed partial class AiJobRunner(IServiceScopeFactory scopes, IOptions<AiJobOptions> options, ILogger<AiJobRunner> logger)
{
    private const int Attempts = 2;

    /// <summary>Rend le nombre de tâches terminées pendant ce tour.</summary>
    public async Task<int> RunOnce(CancellationToken cancellationToken)
    {
        var pending = await PendingJobs(options.Value.BatchSize, cancellationToken);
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
        for (var attempt = 1; attempt <= Attempts; attempt++)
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
            catch (Exception error) when (error is not OperationCanceledException)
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

    private async Task<List<(Guid JobId, Guid UserId)>> PendingJobs(int limit, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CvIaDbContext>();
        // Tâche de fond, tous comptes : aucun filtre user_id, rien n'en sort vers un client.
        var rows = await db.AiJobs.AsNoTracking()
            .Where(j => !db.AiJobCompletedSteps.Any(s => s.JobId == j.Id))
            // Les tâches payées d'abord : des tâches gratuites en nombre ne retardent personne qui a payé.
            .OrderBy(j => j.ReservationId == null).ThenBy(j => j.RequestedAt).ThenBy(j => j.Id)
            .Select(j => new { j.Id, j.UserId })
            .Take(limit)
            .ToListAsync(cancellationToken);
        return rows.Select(r => (r.Id, r.UserId)).ToList();
    }

    // Ni contenu, ni identifiant : seulement le numéro de tentative et la nature de l'erreur.
    [LoggerMessage(Level = LogLevel.Warning, Message = "Tâche IA : tentative {Attempt} en échec ({ErrorType})")]
    private static partial void LogAttemptFailed(ILogger logger, int attempt, string errorType);
}