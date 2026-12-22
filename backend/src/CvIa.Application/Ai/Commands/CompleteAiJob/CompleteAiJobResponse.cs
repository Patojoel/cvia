namespace CvIa.Application.Ai.Commands.CompleteAiJob;

/// <summary><paramref name="IsCompleted"/> est faux si la tâche était déjà terminée.</summary>
public sealed record CompleteAiJobResponse(Guid JobId, bool IsCompleted);