using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Un jeton déjà remplacé revient hors de la grâce : signe d'un vol, la session est révoquée avant le refus (UC-005 R4).</summary>
public sealed class RefreshTokenReused()
    : UnauthenticatedError("SESSION_REVOKED", "La session a été révoquée par sécurité. Reconnecte-toi."), IRecordedRefusal;