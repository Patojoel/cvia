namespace CvIa.Api.Identity.Responses;

/// <summary>La session est renouvelée. Les nouveaux jetons sont dans les cookies, jamais ici.</summary>
/// <param name="AccessTokenExpiresAt">Échéance du nouveau jeton d'accès : le front peut renouveler une minute avant.</param>
public sealed record RenewSessionBody(DateTimeOffset AccessTokenExpiresAt);