using CvIa.Domain.JobAlerts.Errors;
using CvIa.Domain.Shared;

namespace CvIa.Domain.JobAlerts;

/// <summary>
/// UC-103 R1 : ce que le candidat veut recevoir. <see cref="Town"/> et <see cref="ContractType"/> vides : partout, tout contrat.
/// <see cref="MinLevel"/> : la proximité minimale avec son CV (<see cref="Cv.OfferFitLevels"/>).
/// </summary>
public sealed record JobAlertCriteria(string Job, string Town, string ContractType, string MinLevel);

/// <summary>UC-103 : une alerte d'offres, gratuite. L'arrêter la supprime, avec les offres qu'elle a trouvées. Son id vient du front.</summary>
public sealed class JobAlert : AggregateRoot
{
    private JobAlert(Guid id, Guid userId, JobAlertCriteria criteria, DateTimeOffset createdAt)
        : base(id)
    {
        UserId = userId;
        Criteria = criteria;
        CreatedAt = createdAt;
    }

    private JobAlert(Guid id, Guid userId, JobAlertCriteria criteria, DateTimeOffset createdAt, int version)
        : base(id, version)
    {
        UserId = userId;
        Criteria = criteria;
        CreatedAt = createdAt;
    }

    public Guid UserId { get; }

    public JobAlertCriteria Criteria { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    /// <summary>R2 : <paramref name="existing"/> est le nombre d'alertes du compte.</summary>
    public static JobAlert Create(Guid id, Guid userId, JobAlertCriteria criteria, int existing, DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        return existing >= JobAlertRules.MaxAlerts ? throw new JobAlertLimit() : new JobAlert(id, userId, JobAlertRules.Check(criteria), now);
    }

    public static JobAlert Restore(Guid id, Guid userId, JobAlertCriteria criteria, DateTimeOffset createdAt) =>
        new(id, userId, criteria, createdAt, version: 0);

    public void Change(JobAlertCriteria criteria) => Criteria = JobAlertRules.Check(criteria);
}

public interface IJobAlertRepository
{
    Task<JobAlert?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<JobAlert>> ListOfOwner(Guid userId, CancellationToken cancellationToken);

    Task Save(JobAlert alert, CancellationToken cancellationToken);

    Task Delete(JobAlert alert, CancellationToken cancellationToken);
}