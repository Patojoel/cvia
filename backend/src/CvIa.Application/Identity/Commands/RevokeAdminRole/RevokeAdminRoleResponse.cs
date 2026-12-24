namespace CvIa.Application.Identity.Commands.RevokeAdminRole;

/// <summary><paramref name="IsRevoked"/> est faux quand le compte était déjà dans l'état demandé : rien n'a changé.</summary>
public sealed record RevokeAdminRoleResponse(Guid UserId, bool IsRevoked);