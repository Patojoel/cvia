namespace CvIa.Domain.Identity;

/// <summary>Le lien de confirmation en attente d'un compte : seule l'empreinte du jeton est gardée (UC-008 A5, UC-009 C2).</summary>
public sealed record EmailConfirmation(byte[] TokenHash, DateTimeOffset SentAt, DateTimeOffset ExpiresAt);