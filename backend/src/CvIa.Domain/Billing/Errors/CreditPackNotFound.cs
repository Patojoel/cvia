using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-023 R2 : pack inconnu ou d'un autre pays que celui du compte.</summary>
public sealed class CreditPackNotFound() : NotFoundError("CREDIT_PACK_NOT_FOUND", "Ce pack n'existe pas.");