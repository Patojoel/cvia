namespace CvIa.Application.JobOffers.Queries.GetMyJobOffer;

/// <summary>Port de lecture d'une offre du candidat (trois tables : SQL pur).</summary>
public interface IMyJobOfferReader
{
    Task<JobOfferReadModel?> Find(Guid userId, Guid offerId, CancellationToken cancellationToken);
}