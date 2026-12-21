using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-023 R5 : le numéro qui paie ne suit pas le format national du pays du compte.</summary>
public sealed class PayerNumberInvalid() : BusinessRuleViolation("PAYER_NUMBER_INVALID", "Le numéro Mobile Money n'est pas valide.");