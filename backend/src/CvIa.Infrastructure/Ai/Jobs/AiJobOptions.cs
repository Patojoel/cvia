using System.ComponentModel.DataAnnotations;

namespace CvIa.Infrastructure.Ai.Jobs;

/// <summary>Section <c>Ai</c> : l'assistant branché et le rythme du worker.</summary>
internal sealed class AiJobOptions
{
    public const string SectionName = "Ai";

    /// <summary>Branche l'assistant scripté (Development, Test). Sans lui, et tant qu'aucun fournisseur réel n'est choisi : <c>AI_UNAVAILABLE</c>.</summary>
    public bool EnableScriptedAssistant { get; set; }

    /// <summary>Délai entre deux tours du worker quand il n'a rien trouvé.</summary>
    [Range(1, 600)]
    public int PollSeconds { get; set; } = 2;

    /// <summary>Tâches prises au plus par tour.</summary>
    [Range(1, 1_000)]
    public int BatchSize { get; set; } = 10;

    /// <summary>Comptes servis en même temps par file ; les tâches d'un même compte se suivent, dans l'ordre.</summary>
    [Range(1, 50)]
    public int AccountsAtOnce { get; set; } = 4;
}