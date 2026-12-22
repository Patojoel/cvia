namespace CvIa.Application.Cv.Commands.RequestPhotoRetouch;

/// <summary>La tâche de retouche, à suivre par <c>GET /me/ai-jobs/{id}</c>.</summary>
public sealed record RequestPhotoRetouchResponse(Guid JobId);