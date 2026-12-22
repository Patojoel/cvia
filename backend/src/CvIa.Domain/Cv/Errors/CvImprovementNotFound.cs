using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>L'amélioration n'existe pas, n'est pas encore prête, ou appartient à un autre compte.</summary>
public sealed class CvImprovementNotFound() : NotFoundError("CV_IMPROVEMENT_NOT_FOUND", "Cette amélioration est introuvable.");