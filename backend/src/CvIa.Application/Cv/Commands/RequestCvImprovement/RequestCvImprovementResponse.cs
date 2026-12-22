namespace CvIa.Application.Cv.Commands.RequestCvImprovement;

/// <summary>La tâche d'amélioration, à suivre par <c>GET /me/ai-jobs/{id}</c> ; son résultat se lit par <c>GET /me/cv/improvements/{id}</c>.</summary>
public sealed record RequestCvImprovementResponse(Guid JobId, int Credits);