using CvIa.Domain.JobSearches;

namespace CvIa.Domain.JobAlerts;

/// <summary>
/// UC-121 A3 : une annonce donnée par une alerte, avec sa proximité du CV. <see cref="Id"/> devient l'id de l'offre quand le candidat
/// l'ouvre.
/// </summary>
public sealed record JobAlertOffer(Guid Id, Guid UserId, Guid AlertId, JobPosting Posting, string Level, DateTimeOffset FoundAt);

public interface IJobAlertOfferRepository
{
    /// <summary>Les offres reçues depuis ce moment, pour la limite du jour.</summary>
    Task<int> CountSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken);

    Task<JobAlertOffer?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken);

    Task Add(IReadOnlyList<JobAlertOffer> offers, CancellationToken cancellationToken);
}