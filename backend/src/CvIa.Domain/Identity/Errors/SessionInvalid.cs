using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Cookie de renouvellement absent ou jeton inconnu.</summary>
public sealed class SessionInvalid() : UnauthenticatedError("SESSION_INVALID", "La session est invalide. Reconnecte-toi.");