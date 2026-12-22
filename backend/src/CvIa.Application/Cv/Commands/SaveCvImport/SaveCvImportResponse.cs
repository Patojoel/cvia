namespace CvIa.Application.Cv.Commands.SaveCvImport;

/// <summary>L'import enregistré (même id que la tâche).</summary>
public sealed record SaveCvImportResponse(Guid ImportId);