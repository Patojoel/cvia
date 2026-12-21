namespace CvIa.Application.Identity.Commands.SignInWithGoogle;

/// <summary>Résultat de la connexion, jetons en clair : l'API les pose dans des cookies et ne renvoie jamais cet objet en JSON.</summary>
public sealed record SignInWithGoogleResponse(
    Guid UserId,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt)
{
    public override string ToString() => $"{nameof(SignInWithGoogleResponse)} {{ UserId = {UserId} }}";
}