using CvIa.Domain.Cv;

namespace CvIa.Application.Cv.Queries.GetMyCvImport;

/// <summary>UC-034 : ce que l'assistant a lu, à vérifier (E07).</summary>
public sealed record CvImportReadModel(Guid Id, CvDocument Document);