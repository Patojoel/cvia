namespace CvIa.Domain.JobCatalog;

public interface IJobSourceTrialRepository
{
    /// <summary>Retient la source jusqu'à la fin de la transaction : deux demandes d'essai passent l'une après l'autre.</summary>
    Task LockSource(Guid sourceId, CancellationToken cancellationToken);

    /// <summary>Vrai si un essai de la source a une tâche sans fin.</summary>
    Task<bool> IsRunning(Guid sourceId, CancellationToken cancellationToken);

    Task<JobSourceTrial?> FindByJob(Guid jobId, CancellationToken cancellationToken);

    /// <summary>
    /// Les essais demandés depuis <paramref name="since"/>, toutes sources confondues, et le plus ancien. Retient les demandes d'essai de tout
    /// le service jusqu'à la fin de la transaction : le plafond ne se dépasse pas à deux.
    /// </summary>
    Task<(int Count, DateTimeOffset? Oldest)> LockRequestedSince(DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>Le dernier essai terminé de cette révision a lu au moins une annonce.</summary>
    Task<bool> HasSucceeded(Guid sourceId, int revision, CancellationToken cancellationToken);

    /// <summary>Faux dès que la source est écartée, ou que son adresse ou son mode a changé : l'essai s'arrête. Lu à chaque appel.</summary>
    Task<bool> IsStillWanted(Guid sourceId, int revision, CancellationToken cancellationToken);

    Task Add(JobSourceTrial trial, CancellationToken cancellationToken);

    Task SaveReport(Guid jobId, TrialReport report, CancellationToken cancellationToken);
}