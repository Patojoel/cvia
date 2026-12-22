using CvIa.Application.Cv.Queries.GetMyCvPhoto;
using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyCvPhotoImage;

public sealed record GetMyCvPhotoImageQuery(Guid UserId, CvPhotoVariant Variant) : IQuery<CvPhotoImage>;