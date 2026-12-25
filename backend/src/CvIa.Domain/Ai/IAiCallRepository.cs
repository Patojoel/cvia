namespace CvIa.Domain.Ai;

/// <summary>Les appels au modèle, en ajout seul.</summary>
public interface IAiCallRepository
{
    Task Add(AiCall call, CancellationToken cancellationToken);
}