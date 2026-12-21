using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Google ne répond pas ou refuse le code : rien n'est créé, le visiteur peut réessayer (UC-004 R1).</summary>
public sealed class GoogleSignInUnavailable() : ServiceUnavailableError("GOOGLE_UNAVAILABLE", "La connexion avec Google est indisponible. Réessaie dans un instant.");