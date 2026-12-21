namespace CvIa.Domain.Identity;

/// <summary>
/// Exception documentée à « toute méthode prend le userId » : la possession du jeton de renouvellement tient lieu d'identité,
/// et on ne sait pas qui est le propriétaire avant de l'avoir trouvé.
/// </summary>
public interface ISessionRepository
{
    /// <summary>La session dont un des jetons a cette empreinte (même un jeton déjà remplacé), ou <c>null</c>.</summary>
    Task<Session?> FindByRefreshTokenHash(byte[] tokenHash, CancellationToken cancellationToken);

    Task Save(Session session, CancellationToken cancellationToken);
}