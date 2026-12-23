namespace CvIa.Infrastructure.Ai.Persistence;

/// <summary>L'intention « faire une tâche IA », insérée une fois avec la réservation de ses crédits.</summary>
internal sealed class AiJobRecord
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Kind { get; set; } = "";
    public Guid? ReservationId { get; set; }
    public string IdempotencyKey { get; set; } = "";
    public DateTimeOffset RequestedAt { get; set; }
}

/// <summary>Ce que la tâche lit (fichier, réponses) ; la ligne est effacée à la fin de la tâche.</summary>
internal sealed class AiJobInputRecord
{
    public Guid JobId { get; set; }
    public Guid UserId { get; set; }
    public string ContentType { get; set; } = "";
    public byte[] Content { get; set; } = [];
}

/// <summary>La fin d'une tâche, réussie ou échouée, insérée une fois.</summary>
internal sealed class AiJobCompletedStepRecord
{
    public Guid JobId { get; set; }
    public Guid UserId { get; set; }
    public string Outcome { get; set; } = "";
    public string? ErrorCode { get; set; }
    public DateTimeOffset CompletedAt { get; set; }
}