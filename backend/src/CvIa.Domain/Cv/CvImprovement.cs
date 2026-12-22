namespace CvIa.Domain.Cv;

/// <summary>
/// UC-047 : les propositions de l'IA pour les sections demandées (deux variantes, R9), à garder ou non par le candidat. Chaque proposition est
/// le CV complet où seules ces sections changent. Son id est celui de la tâche. Elle ne modifie jamais le CV global (R5).
/// </summary>
public sealed record CvImprovement(Guid Id, Guid UserId, IReadOnlyList<CvSection> Sections, IReadOnlyList<CvDocument> Proposals, DateTimeOffset CreatedAt);