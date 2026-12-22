using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Ai.Errors;

/// <summary>La tâche n'existe pas ou appartient à un autre compte.</summary>
public sealed class AiJobNotFound() : NotFoundError("AI_JOB_NOT_FOUND", "Cette tâche est introuvable.");