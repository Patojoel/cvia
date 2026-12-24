namespace CvIa.Domain.Identity;

/// <summary>UC-070 : le rôle admin d'un compte. Sa présence fait l'admin ; son historique est au journal.</summary>
public sealed record AdminRole(DateTimeOffset GrantedAt);