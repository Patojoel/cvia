namespace CvIa.Application.Identity.Commands.RenewSession;

/// <summary>Résultat du renouvellement, jetons en clair : l'API les pose dans des cookies et ne renvoie jamais cet objet en JSON.</summary>
public sealed record RenewSessionResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt)
{
    public override string ToString() => nameof(RenewSessionResponse);
}