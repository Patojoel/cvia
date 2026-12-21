using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Le dernier renouvellement date de 30 jours ou plus (UC-005 R2).</summary>
public sealed class SessionExpired() : UnauthenticatedError("SESSION_EXPIRED", "La session a expiré. Reconnecte-toi.");