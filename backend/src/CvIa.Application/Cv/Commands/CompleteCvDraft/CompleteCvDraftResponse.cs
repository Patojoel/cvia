namespace CvIa.Application.Cv.Commands.CompleteCvDraft;

/// <summary>La tâche qui compose le CV ; le front la suit par <c>GET /me/ai-jobs/{id}</c>.</summary>
public sealed record CompleteCvDraftResponse(Guid JobId);