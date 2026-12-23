namespace CvIa.Application.Cv.Commands.EditTailoredCv;

/// <summary>Le CV adapté enregistré, sa nouvelle version et son score recalculé (R5).</summary>
public sealed record EditTailoredCvResponse(Guid TailoredCvId, int Version, int ScoreAfter);