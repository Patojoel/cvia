namespace CvIa.Application.Identity.Ports;

/// <summary>Le jeton d'accès signé et son échéance.</summary>
public sealed record IssuedAccessToken(string Value, DateTimeOffset ExpiresAt);

/// <summary>Émet le JWT d'accès court (15 minutes) d'un utilisateur.</summary>
public interface IAccessTokenIssuer
{
    IssuedAccessToken Issue(Guid userId, DateTimeOffset now);
}