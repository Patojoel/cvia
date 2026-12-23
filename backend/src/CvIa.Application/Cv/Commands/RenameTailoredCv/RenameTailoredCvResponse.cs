namespace CvIa.Application.Cv.Commands.RenameTailoredCv;

/// <summary>Le titre enregistré et la nouvelle version.</summary>
public sealed record RenameTailoredCvResponse(Guid TailoredCvId, int Version, string Title);