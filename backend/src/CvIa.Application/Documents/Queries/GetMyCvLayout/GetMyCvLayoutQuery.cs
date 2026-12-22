using CvIa.Application.Shared;

namespace CvIa.Application.Documents.Queries.GetMyCvLayout;

public sealed record GetMyCvLayoutQuery(Guid UserId) : IQuery<CvLayoutReadModel>;