namespace CvIa.Domain.Ai;

/// <summary>Le compte d'un appel au moment où il a lieu ; vide pour un appel sans compte connu.</summary>
public sealed record AiCallAccount(Guid? UserId, string? CountryCode, string? UiLanguage)
{
    public static readonly AiCallAccount Unknown = new(null, null, null);
}

/// <summary>Ce que le modèle a répondu : ni consigne ni contenu.</summary>
public sealed record AiCallResult(string Action, string Model, string PromptVersion, string Outcome, long? InputTokens, long? OutputTokens);

/// <summary>UC-082 : un appel au modèle, inscrit une fois. Son coût est fixé à l'inscription et ne se recalcule pas (R4).</summary>
public sealed record AiCall(Guid Id, AiCallAccount Account, Guid? JobId, DateTimeOffset CalledAt, AiCallResult Result, long? CostUsdMicros)
{
    public static AiCall Record(Guid id, AiCallAccount account, Guid? jobId, DateTimeOffset calledAt, AiCallResult result, AiModelPrice? price) =>
        new(id, account, jobId, calledAt, result, AiCost.Compute(result.InputTokens, result.OutputTokens, price));
}