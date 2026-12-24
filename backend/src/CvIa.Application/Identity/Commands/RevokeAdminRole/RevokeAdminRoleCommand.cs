using CvIa.Application.Shared;

namespace CvIa.Application.Identity.Commands.RevokeAdminRole;

/// <summary>
/// UC-071 : retirer le rôle admin. Commande de l'exploitant seul (aucune route) : le compte est désigné par <paramref name="UserId"/>
/// ou, à défaut, par son numéro au format E.164.
/// </summary>
public sealed record RevokeAdminRoleCommand(Guid? UserId, string? PhoneNumber) : ICommand<RevokeAdminRoleResponse>;