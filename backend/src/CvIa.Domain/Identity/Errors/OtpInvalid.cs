using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Code faux : le rejet est enregistré avant le refus (UC-003 R1, R3).</summary>
public sealed class OtpInvalid(int remainingAttempts)
    : BusinessRuleViolation("OTP_INVALID", "Ce code n'est pas le bon."), IRecordedRefusal
{
    public int RemainingAttempts { get; } = remainingAttempts;

    public override IReadOnlyDictionary<string, object> Details { get; } =
        new Dictionary<string, object> { ["remainingAttempts"] = remainingAttempts };
}