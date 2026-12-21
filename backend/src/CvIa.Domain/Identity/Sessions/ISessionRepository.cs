namespace CvIa.Domain.Identity;

/// <summary><c>FindByRefreshTokenHash</c> (la possession du jeton tient lieu d'identité) arrive avec UC-005.</summary>
public interface ISessionRepository
{
    Task Save(Session session, CancellationToken cancellationToken);
}