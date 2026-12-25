namespace CvIa.Application.Cv.Commands.EditTailoredCv;

/// <summary>Le CV adapté enregistré, et sa nouvelle version.</summary>
public sealed record EditTailoredCvResponse(Guid TailoredCvId, int Version);