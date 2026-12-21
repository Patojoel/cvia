namespace CvIa.Domain.Shared;

public interface IDomainEvent
{
    /// <summary>Quand le fait s'est produit, à l'heure donnée par le handler (jamais lue dans le domaine).</summary>
    DateTimeOffset OccurredAt { get; }
}