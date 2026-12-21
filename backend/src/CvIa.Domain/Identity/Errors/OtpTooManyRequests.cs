using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

public sealed class OtpTooManyRequests(int retryAfterSeconds)
    : BusinessRuleViolation("OTP_TOO_MANY_REQUESTS", "Trop de codes demandés. Réessaie plus tard.")
{
    public int RetryAfterSeconds { get; } = retryAfterSeconds;

    public override IReadOnlyDictionary<string, object> Details { get; } =
        new Dictionary<string, object> { ["retryAfterSeconds"] = retryAfterSeconds };
}