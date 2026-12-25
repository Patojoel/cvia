namespace CvIa.Infrastructure.Ai.Persistence;

/// <summary>UC-082 : un appel au modèle, pour qui et quand.</summary>
internal sealed class AiCallRecord
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public Guid? JobId { get; set; }
    public string? CountryCode { get; set; }
    public string? UiLanguage { get; set; }
    public string Action { get; set; } = "";
    public DateTimeOffset CalledAt { get; set; }
}

/// <summary>Ce que l'appel a donné et coûté : ni consigne ni contenu.</summary>
internal sealed class AiCallResultRecord
{
    public Guid CallId { get; set; }
    public string Model { get; set; } = "";
    public string PromptVersion { get; set; } = "";
    public string Outcome { get; set; } = "";
    public int? InputTokens { get; set; }
    public int? OutputTokens { get; set; }
    public long? CostUsdMicros { get; set; }
}

/// <summary>Le tarif d'un modèle à partir d'une date ; un nouveau tarif est une nouvelle ligne.</summary>
internal sealed class AiModelPriceRecord
{
    public Guid Id { get; set; }
    public string Model { get; set; } = "";
    public DateTimeOffset ValidFrom { get; set; }
    public long InputUsdMicrosPerMtok { get; set; }
    public long OutputUsdMicrosPerMtok { get; set; }
}