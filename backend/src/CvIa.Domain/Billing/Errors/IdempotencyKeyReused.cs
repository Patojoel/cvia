using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Billing.Errors;

/// <summary>UC-023 R7 : la clé d'idempotence a déjà servi pour un autre pack ou un autre moyen de paiement.</summary>
public sealed class IdempotencyKeyReused() : ConflictError("IDEMPOTENCY_KEY_REUSED", "Cette clé d'envoi a déjà servi pour un autre paiement.");