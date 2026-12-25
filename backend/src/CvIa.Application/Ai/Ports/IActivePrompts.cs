using CvIa.Domain.Ai;

namespace CvIa.Application.Ai.Ports;

/// <summary>UC-084 : la version de consignes à utiliser pour un appel.</summary>
public interface IActivePrompts
{
    /// <summary>Celle fixée par la tâche en cours, sinon celle choisie à cet instant.</summary>
    Task<PromptVersion> For(string family, CancellationToken cancellationToken);

    /// <summary>Les versions en cours de toutes les familles, pour qu'une tâche garde les siennes (R3).</summary>
    Task<IReadOnlyDictionary<string, string>> Snapshot(CancellationToken cancellationToken);
}