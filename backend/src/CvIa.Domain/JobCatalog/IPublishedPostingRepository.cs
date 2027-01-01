namespace CvIa.Domain.JobCatalog;

public interface IPublishedPostingRepository
{
    /// <summary>L'annonce, tenue jusqu'à la fin de la transaction. <c>JobPostingNotFound</c> si elle n'est plus là.</summary>
    Task<PublishedPosting> Get(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// UC-119 R14 : efface l'annonce et garde son empreinte ; les pages qui la portaient ne seront plus relues.
    /// </summary>
    Task Remove(PublishedPosting posting, DateTimeOffset at, CancellationToken cancellationToken);
}