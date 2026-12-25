namespace CvIa.Domain.Billing;

/// <summary>UC-076 : qui a corrigé, pourquoi et avec quelle clé d'envoi. Le commentaire ne vit qu'au journal (R8).</summary>
public sealed record CreditAdjustment(
    Guid EntryId, Guid UserId, Guid AdminId, CreditAdjustmentReason Reason, int Amount, string IdempotencyKey);

/// <summary>
/// R9 : ce que la correction répare, un paiement jamais crédité ou une tâche débitée, avec les crédits qui étaient en jeu. Une cause ne se
/// corrige qu'une fois (unicité au grand livre).
/// </summary>
public sealed record CreditAdjustmentSource(Guid Id, int Credits);