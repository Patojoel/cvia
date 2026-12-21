using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

/// <summary>Le numéro est celui d'un autre compte (UC-012 R7) : refusé après le bon code, sans fusion.</summary>
public sealed class PhoneNumberTaken() : BusinessRuleViolation("PHONE_NUMBER_TAKEN", "Ce numéro est déjà utilisé par un autre compte.");