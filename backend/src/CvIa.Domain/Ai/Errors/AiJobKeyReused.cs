using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Ai.Errors;

/// <summary>La clé d'idempotence a déjà servi pour une tâche d'un autre genre.</summary>
public sealed class AiJobKeyReused() : ConflictError("IDEMPOTENCY_KEY_REUSED", "Cette clé d'envoi a déjà servi pour une autre demande.");