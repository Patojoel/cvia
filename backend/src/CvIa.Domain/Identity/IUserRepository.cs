namespace CvIa.Domain.Identity;

/// <summary>
/// Exception documentée à « toute méthode prend le userId » : la connexion cherche le compte avant de savoir qui il est,
/// par son numéro. <c>FindByGoogleId</c> et <c>EmailIsTaken</c> arrivent avec UC-004.
/// </summary>
public interface IUserRepository
{
    Task<User?> FindByPhone(PhoneNumber phoneNumber, CancellationToken cancellationToken);

    Task Save(User user, CancellationToken cancellationToken);
}