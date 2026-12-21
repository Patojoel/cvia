namespace CvIa.Domain.Shared.Errors;

public abstract class DomainError(string code, string message) : Exception(message)
{
    private static readonly IReadOnlyDictionary<string, object> NoDetails = new Dictionary<string, object>();

    public string Code { get; } = code;

    /// <summary>Valeurs numériques utiles au front (ex. <c>retryAfterSeconds</c>), jamais de donnée personnelle.</summary>
    public virtual IReadOnlyDictionary<string, object> Details => NoDetails;
}