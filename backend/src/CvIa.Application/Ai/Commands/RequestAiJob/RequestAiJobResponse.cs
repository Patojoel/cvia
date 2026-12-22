namespace CvIa.Application.Ai.Commands.RequestAiJob;

/// <summary>La tâche demandée, ou celle déjà demandée avec la même clé.</summary>
public sealed record RequestAiJobResponse(Guid JobId);