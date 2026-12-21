namespace CvIa.Domain.Identity;

/// <summary>Le lien d'un compte avec son identifiant Google.</summary>
public sealed record GoogleLink(string GoogleId, DateTimeOffset LinkedAt);