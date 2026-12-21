using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

public sealed class OtpChannelUnavailable()
    : BusinessRuleViolation("OTP_CHANNEL_UNAVAILABLE", "Ce canal d'envoi n'est pas disponible dans ce pays.");