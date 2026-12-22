using CvIa.Application.Shared;

namespace CvIa.Application.Cv.Queries.GetMyCvDraft;

public sealed record GetMyCvDraftQuery(Guid UserId) : IQuery<CvDraftReadModel>;