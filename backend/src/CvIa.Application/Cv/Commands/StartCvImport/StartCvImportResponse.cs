namespace CvIa.Application.Cv.Commands.StartCvImport;

/// <summary>La tâche de lecture ; son id est aussi celui de l'import lu.</summary>
public sealed record StartCvImportResponse(Guid JobId);