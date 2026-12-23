namespace CvIa.Domain.JobOffers;

/// <summary>Écriture des offres. Une offre d'un autre compte est introuvable.</summary>
public interface IJobOfferRepository
{
    Task<JobOffer?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken);

    /// <summary>R6 : le nombre d'offres données depuis <paramref name="since"/>.</summary>
    Task<int> CountSince(Guid userId, DateTimeOffset since, CancellationToken cancellationToken);

    Task Save(JobOffer offer, CancellationToken cancellationToken);
}