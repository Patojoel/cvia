using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-023 R1 : il faut un numéro vérifié sur le compte pour payer.</summary>
public sealed class PhoneNumberRequired() : BusinessRuleViolation("PHONE_NUMBER_REQUIRED", "Ajoutez et vérifiez votre numéro pour recharger.");