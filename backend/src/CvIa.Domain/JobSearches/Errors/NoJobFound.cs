using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.JobSearches.Errors;

/// <summary>UC-096 R3 : rien trouvé ; les crédits reviennent.</summary>
public sealed class NoJobFound() : BusinessRuleViolation(ErrorCode, "Aucune offre en ce moment pour ce métier et cette ville.")
{
    /// <summary>Relu dans la fin de la tâche : une recherche vide se rouvre et se compte (R10, R13).</summary>
    public const string ErrorCode = "NO_JOB_FOUND";
}