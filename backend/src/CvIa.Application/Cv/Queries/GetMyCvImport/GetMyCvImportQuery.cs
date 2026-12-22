using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyCvImport;

public sealed record GetMyCvImportQuery(Guid UserId, Guid ImportId) : IQuery<CvImportReadModel>;