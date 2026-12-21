namespace CvIa.Domain.Identity;

/// <summary>Un jeton de renouvellement : seule son empreinte SHA-256 existe, avec l'étape qui l'a émis.</summary>
public sealed record RefreshToken(Guid StateId, byte[] Hash, DateTimeOffset IssuedAt, DateTimeOffset ExpiresAt);