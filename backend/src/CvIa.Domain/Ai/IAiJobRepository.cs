namespace CvIa.Domain.Ai;

public interface IAiJobRepository
{
    /// <summary>La tâche du compte, ou <c>null</c> si elle n'existe pas ou appartient à un autre compte.</summary>
    Task<AiJob?> Find(Guid userId, Guid jobId, CancellationToken cancellationToken);

    /// <summary>La tâche déjà demandée avec cette clé par ce compte, ou <c>null</c>.</summary>
    Task<AiJob?> FindByKey(Guid userId, string idempotencyKey, CancellationToken cancellationToken);

    /// <summary>Les tâches de ce genre demandées par le compte depuis <paramref name="since"/>.</summary>
    Task<int> CountSince(Guid userId, string kind, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>Les tâches du compte finies avec cette erreur depuis <paramref name="since"/>.</summary>
    Task<int> CountFailedSince(Guid userId, string errorCode, DateTimeOffset since, CancellationToken cancellationToken);

    /// <summary>L'entrée de la tâche, ou <c>null</c> si elle est déjà effacée.</summary>
    Task<AiJobInput?> FindInput(Guid userId, Guid jobId, CancellationToken cancellationToken);

    /// <summary>
    /// Nouvelle tâche : l'insère avec <paramref name="input"/>. Tâche terminée pendant ce chargement : insère sa fin et efface son entrée.
    /// </summary>
    Task Save(AiJob job, AiJobInput? input, CancellationToken cancellationToken);
}