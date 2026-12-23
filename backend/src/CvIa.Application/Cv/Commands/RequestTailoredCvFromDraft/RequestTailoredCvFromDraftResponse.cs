namespace CvIa.Application.Cv.Commands.RequestTailoredCvFromDraft;

/// <summary>La création lancée : à suivre par <c>GET /me/tailored-cvs/{id}</c>.</summary>
public sealed record RequestTailoredCvFromDraftResponse(Guid TailoredCvId, Guid JobId, int Credits);