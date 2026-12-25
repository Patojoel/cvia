using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyTailoredCvScore;

public sealed record GetMyTailoredCvScoreQuery(Guid UserId, Guid TailoredCvId) : IQuery<TailoredCvScoreReadModel>;