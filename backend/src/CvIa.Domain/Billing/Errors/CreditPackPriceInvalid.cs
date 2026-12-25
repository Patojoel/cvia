using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-077 R2 : un prix ni dérisoire (une erreur de saisie, ou des crédits presque donnés) ni démesuré.</summary>
public sealed class CreditPackPriceInvalid()
    : BusinessRuleViolation("CREDIT_PACK_PRICE_INVALID", "Le prix d'un pack est d'au moins 10 par crédit et de 100 millions au plus, dans la plus petite unité de la devise.");