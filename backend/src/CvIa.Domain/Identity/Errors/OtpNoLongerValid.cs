using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Code déjà utilisé (hors du délai de rejeu, ou par un autre appareil).</summary>
public sealed class OtpNoLongerValid() : BusinessRuleViolation("OTP_NO_LONGER_VALID", "Ce code n'est plus valable.");