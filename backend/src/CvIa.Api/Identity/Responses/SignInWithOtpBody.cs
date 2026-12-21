namespace CvIa.Api.Identity.Responses;

/// <summary>Le visiteur est connecté. Les jetons sont dans les cookies, jamais ici.</summary>
/// <param name="UserId">Identifiant du compte.</param>
/// <param name="UiLanguage">Langue de l'interface du compte : fr ou en.</param>
/// <param name="AccessTokenExpiresAt">Échéance du jeton d'accès : le front peut renouveler une minute avant.</param>
public sealed record SignInWithOtpBody(Guid UserId, string UiLanguage, DateTimeOffset AccessTokenExpiresAt);