namespace CvIa.Application.Identity.Commands.LogOut;

/// <summary>Résultat de la déconnexion.</summary>
/// <param name="IsLoggedOut"><c>true</c> si cet appel a terminé la session ; <c>false</c> si rien n'était à terminer (UC-006 R5).</param>
public sealed record LogOutResponse(bool IsLoggedOut);