using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyCoverLetter;

public sealed record GetMyCoverLetterQuery(Guid UserId, Guid TailoredCvId) : IQuery<CoverLetterReadModel>;