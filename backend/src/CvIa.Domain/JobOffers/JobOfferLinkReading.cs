namespace CvIa.Domain.JobOffers;

/// <summary>
/// UC-052 R5 : la lecture d'un lien, partagée entre tous les candidats (R12 du PRD) : une page publique, sans donnée d'un candidat.
/// Une correction de fiche ne la change jamais (UC-053 R2).
/// </summary>
public sealed record JobOfferLinkReading(Guid Id, string UrlHash, string Url, JobOfferSheet Sheet, DateTimeOffset ReadAt)
{
    public bool IsFresh(DateTimeOffset now) => now - ReadAt <= JobOfferLinks.ReuseFor;
}

/// <summary>Les lectures partagées des liens : une par adresse normalisée.</summary>
public interface IJobOfferLinkReadingRepository
{
    Task<JobOfferLinkReading?> Find(string urlHash, CancellationToken cancellationToken);

    /// <summary>Ajoute la lecture, ou remplace une lecture périmée de la même adresse.</summary>
    Task Put(JobOfferLinkReading reading, CancellationToken cancellationToken);
}