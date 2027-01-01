namespace CvIa.Domain.Ai;

/// <summary>
/// UC-084 : une version livrée d'une famille de consignes. <see cref="Instructions"/> part de la consigne écrite dans le code, avec le code
/// de l'action : la première version la rend telle quelle, une suivante la remplace pour les appels qu'elle change. Le contrôle du schéma et
/// l'anti-invention restent dans les adapters, hors de la consigne (R4).
/// </summary>
public sealed record PromptVersion(string Name, Func<string, string, string> Instructions)
{
    /// <summary>La version qui garde les consignes écrites dans le code.</summary>
    public static PromptVersion AsWritten(string name) => new(name, (_, instructions) => instructions);
}

/// <summary>Les versions livrées d'une famille, de la plus ancienne à la plus récente.</summary>
public sealed record PromptFamily(string Name, IReadOnlyList<PromptVersion> Versions)
{
    public const string CvAssistant = "cv-assistant";

    public const string JobOfferReader = "job-offer-reader";

    public const string PhotoRetouch = "photo-retouch";

    public const string PostingReader = "posting-reader";

    /// <summary>La version utilisée : celle choisie si elle est livrée, sinon la plus récente (une version retirée du code).</summary>
    public PromptVersion Effective(string? chosen) => Versions.FirstOrDefault(v => v.Name == chosen) ?? Versions[^1];

    public bool Delivers(string version) => Versions.Any(v => v.Name == version);
}