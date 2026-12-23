namespace CvIa.Application.Cv.Commands.RequestCoverLetter;

/// <summary>L'écriture lancée : à suivre par <c>GET /me/tailored-cvs/{id}/letter</c>.</summary>
public sealed record RequestCoverLetterResponse(Guid TailoredCvId, Guid JobId, int Credits);