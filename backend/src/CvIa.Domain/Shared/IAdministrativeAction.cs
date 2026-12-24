namespace CvIa.Domain.Shared;

/// <summary>
/// UC-073 : un fait dû à une action d'administration. Il est inscrit au journal dans la même transaction que la modification (RC3).
/// Il ne porte que des identifiants : ni numéro, ni e-mail, ni contenu.
/// </summary>
public interface IAdministrativeAction : IDomainEvent
{
    /// <summary>L'admin qui agit ; <c>null</c> pour l'exploitant.</summary>
    Guid? ActorId { get; }

    string Action { get; }

    string TargetId { get; }

    IReadOnlyList<AuditedChange> Changes { get; }

    string? Reason { get; }
}