using CvIa.Domain.JobSearches;

namespace CvIa.Domain.JobAlerts;

/// <summary>
/// UC-103 : une annonce comparée au CV pour une alerte. Une annonce trop loin du CV est gardée aussi, sans être montrée : elle n'est pas
/// comparée une deuxième fois. <see cref="Id"/> devient l'id de l'offre quand le candidat l'ouvre.
/// </summary>
public sealed record JobAlertOffer(Guid Id, Guid UserId, Guid AlertId, JobPosting Posting, string Level, DateTimeOffset FoundAt);

public interface IJobAlertOfferRepository
{
    /// <summary>R4 : les annonces déjà vues par ce compte, par le résumé de leur adresse.</summary>
    Task<IReadOnlySet<string>> KnownUrls(Guid userId, CancellationToken cancellationToken);

    Task<JobAlertOffer?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken);

    Task Add(IReadOnlyList<JobAlertOffer> offers, CancellationToken cancellationToken);
}