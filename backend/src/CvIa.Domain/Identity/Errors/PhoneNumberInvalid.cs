using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Identity.Errors;

public sealed class PhoneNumberInvalid()
    : BusinessRuleViolation("PHONE_NUMBER_INVALID", "Ce numéro de téléphone n'est pas valide.");