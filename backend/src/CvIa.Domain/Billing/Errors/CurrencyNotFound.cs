using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>Q13 : un taux ne se règle que pour la devise d'un pays.</summary>
public sealed class CurrencyNotFound() : NotFoundError("CURRENCY_NOT_FOUND", "Aucun pays n'utilise cette devise.");