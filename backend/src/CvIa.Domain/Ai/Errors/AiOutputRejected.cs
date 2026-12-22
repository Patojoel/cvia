using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Ai.Errors;

/// <summary>La réponse de l'assistant ne respecte pas le format attendu (R7 du PRD) : la tâche échoue et les crédits reviennent.</summary>
public sealed class AiOutputRejected() : ServiceUnavailableError("AI_OUTPUT_REJECTED", "La lecture n'a pas abouti. Vos crédits vous sont rendus.");