namespace CvIa.Api.Shared.Authentication;

/// <summary>
/// UC-072 : le rôle admin n'est jamais dans le jeton. Le claim est posé à chaque requête par le serveur, d'après la base,
/// et la politique <see cref="PolicyName"/> l'exige.
/// </summary>
internal static class AdminAccess
{
    public const string PolicyName = "Admin";
    public const string ClaimType = "cvia_admin";
    public const string ClaimValue = "true";
}