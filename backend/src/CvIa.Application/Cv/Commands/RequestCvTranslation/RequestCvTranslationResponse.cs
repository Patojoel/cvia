namespace CvIa.Application.Cv.Commands.RequestCvTranslation;

/// <summary>La traduction lancée : à suivre par <c>GET /me/tailored-cvs/{id}</c>.</summary>
public sealed record RequestCvTranslationResponse(Guid TailoredCvId, Guid JobId, int Credits);