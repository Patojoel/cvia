using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyCvPhoto;

public sealed record GetMyCvPhotoQuery(Guid UserId) : IQuery<CvPhotoReadModel>;