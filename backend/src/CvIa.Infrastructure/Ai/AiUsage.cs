using Microsoft.Extensions.AI;

namespace CvIa.Infrastructure.Ai;

/// <summary>
/// UC-082 : les jetons écrits qui se paient. Gemini compte à part ceux de la réflexion, facturés au prix des jetons écrits.
/// </summary>
internal static class AiUsage
{
    public static long? OutputTokens(UsageDetails? usage) =>
        usage?.OutputTokenCount is { } written ? written + (usage.ReasoningTokenCount ?? 0) : null;
}