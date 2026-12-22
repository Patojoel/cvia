using CvIa.Application.Shared;

namespace CvIa.Application.Documents.Queries.GetMyCvStyle;

public sealed record GetMyCvStyleQuery(Guid UserId) : IQuery<CvStyleReadModel>;