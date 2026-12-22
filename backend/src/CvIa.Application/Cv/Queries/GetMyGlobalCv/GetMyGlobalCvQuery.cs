using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyGlobalCv;

public sealed record GetMyGlobalCvQuery(Guid UserId) : IQuery<GlobalCvReadModel>;