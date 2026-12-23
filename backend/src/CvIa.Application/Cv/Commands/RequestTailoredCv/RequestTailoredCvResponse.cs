namespace CvIa.Application.Cv.Commands.RequestTailoredCv;

/// <summary>La génération lancée : à suivre par <c>GET /me/tailored-cvs/{id}</c> (ou la tâche <c>GET /me/ai-jobs/{jobId}</c>).</summary>
public sealed record RequestTailoredCvResponse(Guid TailoredCvId, Guid JobId, int Credits);