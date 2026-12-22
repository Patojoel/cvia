namespace CvIa.Domain.Cv;

/// <summary>UC-034 : ce que l'assistant a lu dans un ancien CV, à vérifier avant d'en faire le CV global (R9). Son id est celui de la tâche.</summary>
public sealed record CvImport(Guid Id, Guid UserId, CvDocument Document, DateTimeOffset CreatedAt);