namespace CvIa.Application.Identity.Queries.GetAccountAccess;

/// <summary>L'état du compte du jeton : existe-t-il, sa suppression est-elle demandée, a-t-il le rôle admin.</summary>
public sealed record AccountAccessReadModel(bool Exists, bool IsBeingDeleted, bool IsAdmin)
{
    /// <summary>Faux si le compte n'existe plus ou si sa suppression est demandée.</summary>
    public bool IsOpen => Exists && !IsBeingDeleted;
}