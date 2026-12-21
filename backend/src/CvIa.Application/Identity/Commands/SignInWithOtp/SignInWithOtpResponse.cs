namespace CvIa.Application.Identity.Commands.SignInWithOtp;

/// <summary>
/// Résultat de la connexion. Elle contient les jetons en clair : l'API les pose dans des cookies
/// et ne renvoie jamais cet objet en JSON.
/// </summary>
public sealed record SignInWithOtpResponse(
    Guid UserId,
    string UiLanguage,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt)
{
    public override string ToString() => $"{nameof(SignInWithOtpResponse)} {{ UserId = {UserId} }}";
}