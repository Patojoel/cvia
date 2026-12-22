using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyCvImprovement;

public sealed record GetMyCvImprovementQuery(Guid UserId, Guid ImprovementId) : IQuery<CvImprovementReadModel>;