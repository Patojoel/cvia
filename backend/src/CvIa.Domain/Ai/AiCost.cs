namespace CvIa.Domain.Ai;

/// <summary>Le tarif d'un modèle, en micro-dollars par million de jetons.</summary>
public sealed record AiModelPrice(long InputUsdMicrosPerMtok, long OutputUsdMicrosPerMtok);

/// <summary>UC-082 : le coût d'un appel, en micro-dollars, arrondi au micro-dollar supérieur.</summary>
public static class AiCost
{
    private const long TokensPerPrice = 1_000_000;

    /// <summary><c>null</c> si les jetons ou le tarif sont inconnus : jamais 0 (R7).</summary>
    public static long? Compute(long? inputTokens, long? outputTokens, AiModelPrice? price) =>
        inputTokens is { } input && outputTokens is { } output && price is not null
            ? (input * price.InputUsdMicrosPerMtok + output * price.OutputUsdMicrosPerMtok + TokensPerPrice - 1) / TokensPerPrice
            : null;
}