using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyTailoredCv;

public sealed record GetMyTailoredCvQuery(Guid UserId, Guid TailoredCvId) : IQuery<TailoredCvReadModel>;