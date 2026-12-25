using CvIa.Application.Shared;

namespace CvIa.Application.Sharing.Queries.ListMyPublicLinks;

public sealed record ListMyPublicLinksQuery(Guid UserId) : IQuery<IReadOnlyList<PublicLinkReadModel>>;