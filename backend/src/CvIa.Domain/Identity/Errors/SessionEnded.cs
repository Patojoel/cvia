using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>La session a été terminée (déconnexion ou révocation) : elle ne se renouvelle plus (UC-005 R1).</summary>
public sealed class SessionEnded() : UnauthenticatedError("SESSION_ENDED", "La session est terminée. Reconnecte-toi.");