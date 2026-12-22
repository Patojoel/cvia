using CvIa.Domain.Ai;

namespace CvIa.Application.Ai.Ports;

/// <summary>
/// Exécute les tâches d'un genre (<see cref="Kind"/>). Il appelle l'IA hors transaction, puis envoie sa commande de résultat, qui termine
/// la tâche dans la même transaction (<c>CompleteAiJobCommand</c> imbriquée). Une erreur levée fait réessayer une fois, puis échouer la tâche.
/// </summary>
public interface IAiJobExecutor
{
    string Kind { get; }

    Task Run(AiJob job, AiJobInput input, CancellationToken cancellationToken);
}