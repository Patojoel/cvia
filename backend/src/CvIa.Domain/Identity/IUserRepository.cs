namespace CvIa.Domain.Identity;

/// <summary>
/// Exception documentée à « toute méthode prend le userId » (sauf <c>Get</c>) : la connexion cherche le compte avant de savoir qui il est,
/// par son numéro ou son identifiant Google, et l'unicité de l'e-mail se contrôle avant de connaître le compte.
/// </summary>
public interface IUserRepository
{
    /// <summary>Le compte de la session ; <see cref="Errors.UserNotFound"/> s'il n'existe plus (UC-007a).</summary>
    Task<User> Get(Guid userId, CancellationToken cancellationToken);

    Task<User?> FindByPhone(PhoneNumber phoneNumber, CancellationToken cancellationToken);

    Task<User?> FindByGoogleId(string googleId, CancellationToken cancellationToken);

    /// <summary>Un compte utilise déjà cet e-mail (déjà en minuscules). La contrainte UNIQUE de la base tranche les courses.</summary>
    Task<bool> EmailIsTaken(string normalizedEmail, CancellationToken cancellationToken);

    Task Save(User user, CancellationToken cancellationToken);
}