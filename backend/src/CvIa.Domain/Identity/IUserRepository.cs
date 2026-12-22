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

    /// <summary>Le compte dont le lien de confirmation a cette empreinte ; <see cref="Errors.EmailLinkInvalid"/> s'il n'y en a aucun (UC-009 C2).</summary>
    Task<User> GetByEmailConfirmation(byte[] tokenHash, CancellationToken cancellationToken);

    /// <summary>Un compte a déjà vérifié cet e-mail (déjà en minuscules) ; une adresse en attente ne compte pas. L'index UNIQUE partiel tranche les courses.</summary>
    Task<bool> EmailIsTaken(string normalizedEmail, CancellationToken cancellationToken);

    /// <summary>Le compte, ou <c>null</c> s'il n'existe plus (UC-010 renouvellement de session, UC-011 purge).</summary>
    Task<User?> Find(Guid userId, CancellationToken cancellationToken);

    Task Save(User user, CancellationToken cancellationToken);

    /// <summary>UC-011 : efface le compte ; tout ce qui lui appartient part avec lui (clés étrangères en cascade).</summary>
    Task Remove(User user, CancellationToken cancellationToken);
}