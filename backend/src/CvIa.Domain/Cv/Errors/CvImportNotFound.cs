using CvIa.Domain.Shared.Errors;

namespace CvIa.Domain.Cv.Errors;

/// <summary>UC-034 : l'import n'existe pas, n'est pas encore lu, ou appartient à un autre compte.</summary>
public sealed class CvImportNotFound() : NotFoundError("CV_IMPORT_NOT_FOUND", "Cet import est introuvable.");