namespace CvIa.Application.Cv.Commands.ConfirmCvImport;

/// <summary>Le CV global créé et sa version.</summary>
public sealed record ConfirmCvImportResponse(Guid GlobalCvId, int Version);