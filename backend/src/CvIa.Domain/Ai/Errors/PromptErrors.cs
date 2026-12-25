using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Ai.Errors;

/// <summary>UC-084 : une famille de consignes qui n'existe pas.</summary>
public sealed class PromptNotFound() : NotFoundError("PROMPT_NOT_FOUND", "Cette consigne n'existe pas.");

/// <summary>UC-084 R2 : seules les versions livrées avec l'application se choisissent.</summary>
public sealed class PromptVersionUnknown() : BusinessRuleViolation("PROMPT_VERSION_UNKNOWN", "Cette version n'est pas livrée.");