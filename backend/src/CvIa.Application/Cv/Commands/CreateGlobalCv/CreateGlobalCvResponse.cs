namespace CvIa.Application.Cv.Commands.CreateGlobalCv;

/// <summary>Le CV global créé et sa version.</summary>
public sealed record CreateGlobalCvResponse(Guid GlobalCvId, int Version);