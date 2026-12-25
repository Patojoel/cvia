using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-077 R5 : le pays n'a pas de réglages de recharge.</summary>
public sealed class BillingCountryNotFound() : NotFoundError("COUNTRY_NOT_FOUND", "Ce pays n'existe pas.");