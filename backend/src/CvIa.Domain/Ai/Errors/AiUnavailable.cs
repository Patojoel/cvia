using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Ai.Errors;

/// <summary>Aucun assistant IA n'est branché, ou il ne répond pas : l'action peut être relancée plus tard.</summary>
public sealed class AiUnavailable() : ServiceUnavailableError("AI_UNAVAILABLE", "L'assistant est momentanément indisponible. Réessayez dans un instant.");