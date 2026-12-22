using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-031 à UC-034 R1 : un seul CV global par compte.</summary>
public sealed class GlobalCvExists() : ConflictError("GLOBAL_CV_EXISTS", "Vous avez déjà un CV global. Modifiez-le au lieu d'en créer un autre.");