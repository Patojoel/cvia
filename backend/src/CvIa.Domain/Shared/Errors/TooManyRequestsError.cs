namespace CvIa.Domain.Shared.Errors;

/// <summary>Un plafond est atteint : la même demande passera après <see cref="RetryAfterSeconds"/>.</summary>
public abstract class TooManyRequestsError(string code, string message, int retryAfterSeconds) : DomainError(code, message)
{
    public int RetryAfterSeconds { get; } = retryAfterSeconds;

    public override IReadOnlyDictionary<string, object> Details { get; } =
        new Dictionary<string, object> { ["retryAfterSeconds"] = retryAfterSeconds };
}