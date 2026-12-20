namespace CvIa.Domain.Shared.Errors;

public sealed class ConcurrencyConflictError()
    : ConflictError("CONCURRENCY_CONFLICT", "La ressource a été modifiée entre-temps. Recharge-la puis réessaie.");