namespace CvIa.Domain.Identity;

/// <summary>Durées d'une session : vie du jeton de renouvellement (glissante) et délai de grâce du jeton précédent.</summary>
public sealed record SessionPolicy(TimeSpan Lifetime, TimeSpan PreviousTokenGrace);