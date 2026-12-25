using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyGlobalCvScore;

public sealed record GetMyGlobalCvScoreQuery(Guid UserId) : IQuery<GlobalCvScoreReadModel>;