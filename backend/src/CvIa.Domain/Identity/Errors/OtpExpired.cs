using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Code périmé, ou aucun code pour ce numéro (même réponse : on ne révèle pas qu'un numéro a demandé un code).</summary>
public sealed class OtpExpired() : BusinessRuleViolation("OTP_EXPIRED", "Ce code a expiré.");