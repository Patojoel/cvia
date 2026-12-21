using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

public sealed class OtpResendTooEarly(int retryAfterSeconds)
    : BusinessRuleViolation("OTP_RESEND_TOO_EARLY", "Un code vient d'être envoyé. Attends avant d'en demander un autre.")
{
    public int RetryAfterSeconds { get; } = retryAfterSeconds;

    public override IReadOnlyDictionary<string, object> Details { get; } =
        new Dictionary<string, object> { ["retryAfterSeconds"] = retryAfterSeconds };
}