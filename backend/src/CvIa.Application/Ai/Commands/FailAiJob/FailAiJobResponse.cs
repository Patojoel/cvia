namespace CvIa.Application.Ai.Commands.FailAiJob;

/// <summary><paramref name="IsFailed"/> est faux si la tâche était déjà terminée.</summary>
public sealed record FailAiJobResponse(Guid JobId, bool IsFailed);