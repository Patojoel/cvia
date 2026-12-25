namespace CvIa.Domain.Sharing;

/// <summary>Écriture des liens publics. Le lien d'un autre compte est introuvable.</summary>
public interface IPublicLinkRepository
{
    Task<PublicLink?> FindOfOwner(Guid userId, Guid id, CancellationToken cancellationToken);

    /// <summary>Le lien ouvert pour cette page : il y en a un au plus.</summary>
    Task<PublicLink?> FindOfPage(Guid userId, string kind, Guid? tailoredCvId, CancellationToken cancellationToken);

    Task Save(PublicLink link, CancellationToken cancellationToken);

    Task Delete(PublicLink link, CancellationToken cancellationToken);
}