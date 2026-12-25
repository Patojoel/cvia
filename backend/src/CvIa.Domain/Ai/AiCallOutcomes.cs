namespace CvIa.Domain.Ai;

/// <summary>UC-082 R1 : l'issue d'un appel au modèle.</summary>
public static class AiCallOutcomes
{
    public const string Succeeded = "succeeded";

    /// <summary>Sortie hors schéma ou inutilisable (R7).</summary>
    public const string OutputRejected = "output_rejected";

    /// <summary>Refusée par le contrôle anti-invention (R5).</summary>
    public const string FabricationRejected = "fabrication_rejected";

    public const string ProviderFailed = "provider_failed";

    public static readonly IReadOnlyList<string> All = [Succeeded, OutputRejected, FabricationRejected, ProviderFailed];
}