namespace CvIa.Application.Identity.Commands.GrantAdminRole;

/// <summary><paramref name="IsGranted"/> est faux quand le compte était déjà dans l'état demandé : rien n'a changé.</summary>
public sealed record GrantAdminRoleResponse(Guid UserId, bool IsGranted);